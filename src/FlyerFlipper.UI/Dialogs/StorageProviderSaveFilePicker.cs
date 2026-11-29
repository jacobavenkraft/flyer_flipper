using Avalonia.Platform.Storage;
using FlyerFlipper.Core.Export;

namespace FlyerFlipper.UI.Dialogs;

/// <summary>
/// Save dialog backed by Avalonia's storage provider — the same native / portal / managed chain as
/// <see cref="StorageProviderFolderPicker"/>.
/// </summary>
public sealed class StorageProviderSaveFilePicker : ISaveFilePicker
{
    public async Task<SaveFileResult?> PickSaveFileAsync(SaveFileRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (StorageLocations.TopLevelForDialogs() is not { StorageProvider: { CanSave: true } storage })
        {
            return null;
        }

        // One FilePickerFileType per format, kept so the selected one can be mapped back.
        var types = ImageFileFormats.All
            .OrderBy(format => format == request.DefaultFormat ? 0 : 1)
            .Select(format => (Format: format, Type: FileType(format)))
            .ToArray();

        var options = new FilePickerSaveOptions
        {
            Title = "Save image as",
            SuggestedFileName = request.SuggestedFileName,
            // No leading dot: Windows' IFileDialog::SetDefaultExtension expects the bare extension.
            DefaultExtension = ImageFileFormats.Extension(request.DefaultFormat).TrimStart('.'),
            // The default format is listed first and suggested, so it is the type the dialog starts on.
            FileTypeChoices = types.Select(t => t.Type).ToArray(),
            SuggestedFileType = types[0].Type,
            // Off: the app asks itself, about the name it will really write (decision 28f). A Linux desktop
            // portal may still ask on its own; the spec has no way to turn that off.
            ShowOverwritePrompt = false,
            SuggestedStartLocation = await StorageLocations.TryGetFolderAsync(storage, request.StartIn),
        };

        // The "with result" variant also reports which file type was selected, which the plain one does
        // not — needed because Avalonia's managed dialog does not rewrite the extension when it changes.
        var result = await storage.SaveFilePickerWithResultAsync(options);

        // As with folders: a location with no local path is one nothing here could write to.
        if (result.File?.TryGetLocalPath() is not { Length: > 0 } path)
        {
            return null;
        }

        return new SaveFileResult(path, SelectedFormat(types, result.SelectedFileType));
    }

    private static ImageFileFormat? SelectedFormat((ImageFileFormat Format, FilePickerFileType Type)[] types, FilePickerFileType? selected)
    {
        if (selected is null)
        {
            return null;
        }

        // By reference first; by name in case a platform hands back an equivalent copy.
        foreach (var (format, type) in types)
        {
            if (ReferenceEquals(type, selected) || type.Name == selected.Name)
            {
                return format;
            }
        }

        return null;
    }

    private static FilePickerFileType FileType(ImageFileFormat format)
        => new(ImageFileFormats.DisplayName(format))
        {
            Patterns = ImageFileFormats.Extensions(format).Select(extension => "*" + extension).ToArray(),
        };
}
