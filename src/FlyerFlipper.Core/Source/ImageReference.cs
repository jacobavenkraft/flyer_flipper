namespace FlyerFlipper.Core.Source;

/// <summary>
/// Identifies a single image produced by an <see cref="IImageSource"/>.
/// </summary>
/// <param name="FullPath">Absolute path of the image file.</param>
/// <param name="RelativePath">
/// Path relative to the folder the image was found from (e.g. <c>2024\flyer.jpg</c> with subfolders
/// included; just the file name otherwise), or null when it is not known.
/// </param>
public sealed record ImageReference(string FullPath, string? RelativePath = null)
{
    public string FileName => Path.GetFileName(FullPath);

    /// <summary>
    /// What the user sees as the image's name: its relative path, which tells same-named files in different
    /// subfolders apart (decision 29f), else its file name.
    /// </summary>
    public string DisplayName => RelativePath ?? FileName;
}
