using Avalonia.Platform.Storage;

namespace FlyerFlipper.UI.Dialogs;

/// <summary>
/// Folder picker backed by Avalonia's storage provider: the native dialog on Windows, the XDG desktop
/// portal on Linux, and Avalonia's managed dialog where no portal is installed (e.g. WSLg).
/// </summary>
public sealed class StorageProviderFolderPicker : IFolderPicker
{
    public async Task<string?> PickFolderAsync(string? startIn, string? title = null)
    {
        if (StorageLocations.TopLevelForDialogs() is not { StorageProvider: { CanPickFolder: true } storage })
        {
            return null;
        }

        var options = new FolderPickerOpenOptions
        {
            Title = title ?? "Choose an image folder",
            AllowMultiple = false,
            SuggestedStartLocation = await StorageLocations.TryGetFolderAsync(storage, startIn),
        };

        var folders = await storage.OpenFolderPickerAsync(options);

        // TryGetLocalPath returns null for locations with no file-system path, such as a portal
        // handing back a document-provider URI. Nothing downstream could open one of those.
        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }
}
