namespace FlyerFlipper.Core.Export;

/// <summary>The file a save dialog's answer resolves to.</summary>
/// <param name="Path">Where to write.</param>
/// <param name="Format">What to write.</param>
/// <remarks>
/// <see cref="Path"/> can differ from what the dialog returned, so any "replace existing file?" question
/// must be asked about this path, not the dialog's (decision 28f).
/// </remarks>
public sealed record SaveTarget(string Path, ImageFileFormat Format);

/// <summary>
/// Reconciles the file name a save dialog returns with the file type selected in it (decision 28f).
/// </summary>
/// <remarks>
/// Windows' dialog rewrites the extension when the type changes, so the two normally agree. Avalonia's
/// managed dialog (used where Linux has no desktop portal, e.g. WSLg) does not, which leaves the
/// extension we suggested in place after the user picks another type. Hence:
/// <list type="bullet">
/// <item>Name and type agree, or no type was reported: the name decides.</item>
/// <item>The name still carries the <em>suggested</em> extension but another type was selected: the
/// extension is left over from our suggestion, so the selected type wins and the extension is replaced.</item>
/// <item>The name carries a different extension the user typed: the name wins, as it does on Windows.</item>
/// <item>The name has no extension: the selected type supplies one.</item>
/// <item>An extension we cannot write, or no extension and no type: not resolvable.</item>
/// </list>
/// </remarks>
public static class SaveFileNameRules
{
    /// <summary>Resolves the dialog's answer, or returns null with a user-facing <paramref name="error"/>.</summary>
    /// <param name="chosenPath">The path the dialog returned.</param>
    /// <param name="selectedFormat">The file type selected in the dialog, when it reports one.</param>
    /// <param name="suggestedFileName">The file name the dialog was opened with.</param>
    public static SaveTarget? Resolve(string chosenPath, ImageFileFormat? selectedFormat, string suggestedFileName, out string? error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(chosenPath);
        ArgumentNullException.ThrowIfNull(suggestedFileName);

        error = null;
        var extension = System.IO.Path.GetExtension(chosenPath);

        if (ImageFileFormats.TryFromPath(chosenPath, out var named))
        {
            var leftOver = string.Equals(extension, System.IO.Path.GetExtension(suggestedFileName), StringComparison.OrdinalIgnoreCase);
            if (selectedFormat is { } selected && selected != named && leftOver)
            {
                return new SaveTarget(System.IO.Path.ChangeExtension(chosenPath, ImageFileFormats.Extension(selected)), selected);
            }

            return new SaveTarget(chosenPath, named);
        }

        if (extension.Length == 0)
        {
            if (selectedFormat is { } selected)
            {
                // TrimEnd: "name." has no extension either, and should not become "name..png".
                return new SaveTarget(chosenPath.TrimEnd('.') + ImageFileFormats.Extension(selected), selected);
            }

            error = $"Choose a file type: '{System.IO.Path.GetFileName(chosenPath)}' has no extension. Use .jpg, .png, .bmp or .webp.";
            return null;
        }

        error = $"Cannot save as '{extension}'. Use .jpg, .png, .bmp or .webp.";
        return null;
    }
}
