using FlyerFlipper.Core.Source;

namespace FlyerFlipper.Core.Export;

/// <summary>One image of an export and where it goes.</summary>
/// <param name="Source">The original image.</param>
/// <param name="DestinationPath">The file to write.</param>
/// <param name="Format">The format to write it in.</param>
/// <param name="DisplayName">The output path relative to the export folder, for progress and the summary.</param>
/// <param name="Problem">Why this image cannot be exported, or null when it can.</param>
public sealed record ExportItem(ImageReference Source, string DestinationPath, ImageFileFormat Format, string DisplayName, string? Problem = null);

/// <summary>
/// Works out every output file of an Export All before anything is written (decision 28g), and refuses
/// destinations that could overwrite an original.
/// </summary>
public static class ExportPlanner
{
    /// <summary>
    /// Plans exporting <paramref name="images"/>, found by <paramref name="query"/>, to
    /// <paramref name="outputFolder"/>. Returns null with <paramref name="error"/> set when the export as a
    /// whole cannot go ahead. The output folder need not exist yet. Single images that cannot be exported carry an <see cref="ExportItem.Problem"/>.
    /// </summary>
    /// <param name="format">The format to write, or null to keep each source's own.</param>
    public static IReadOnlyList<ExportItem>? Plan(
        IReadOnlyList<ImageReference> images,
        ImageSourceQuery query,
        string? outputFolder,
        ImageFileFormat? format,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(images);
        ArgumentNullException.ThrowIfNull(query);

        if (images.Count == 0)
        {
            error = "There are no images to export.";
            return null;
        }

        if (string.IsNullOrWhiteSpace(outputFolder))
        {
            error = "Choose a folder to export to.";
            return null;
        }

        // A relative path would resolve against wherever the app was started from, and the folder may be
        // created (decision 28g, amended 2026-11-29), so only a full path is accepted.
        if (!IsFullPath(outputFolder.Trim()))
        {
            error = $"'{outputFolder.Trim()}' is not a full folder path.";
            return null;
        }

        string output;
        try
        {
            output = Normalize(outputFolder.Trim());
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            error = $"'{outputFolder}' is not a valid folder path.";
            return null;
        }

        var root = Normalize(query.RootPath);
        if (PathComparer.Equals(output, root))
        {
            error = "That is the image folder. Choose another folder, so the originals cannot be overwritten.";
            return null;
        }

        if (query.Recursive && IsInside(output, root))
        {
            error = "That folder is inside the image folder, whose subfolders are included. Choose a folder outside it.";
            return null;
        }

        // A missing folder is fine: the caller offers to create it. A file of that name is not.
        if (File.Exists(output))
        {
            error = $"'{output}' is a file, not a folder.";
            return null;
        }

        var sources = new HashSet<string>(images.Select(i => Normalize(i.FullPath)), PathComparer);
        var claimed = new Dictionary<string, ExportItem>(PathComparer);
        var items = new List<ExportItem>(images.Count);

        foreach (var image in images)
        {
            var sourcePath = Normalize(image.FullPath);
            var hasOwnFormat = ImageFileFormats.TryFromPath(sourcePath, out var own);
            var target = format ?? (hasOwnFormat ? own : ImageFileFormat.Png);

            // Subfolders are kept, so images of the same name in different folders stay apart.
            var relative = IsInside(sourcePath, root) ? Path.GetRelativePath(root, sourcePath) : Path.GetFileName(sourcePath);

            // The original name is kept when the format is unchanged, so ".jpeg" stays ".jpeg".
            if (!hasOwnFormat || own != target)
            {
                relative = Path.ChangeExtension(relative, ImageFileFormats.Extension(target));
            }

            var destination = Path.Combine(output, relative);
            string? problem = null;
            if (sources.Contains(destination))
            {
                problem = "It would overwrite an original image.";
            }
            else if (claimed.TryGetValue(destination, out var first))
            {
                problem = $"{first.Source.FileName} is already exported under this name.";
            }

            var item = new ExportItem(image, destination, target, relative, problem);
            if (problem is null)
            {
                claimed[destination] = item;
            }

            items.Add(item);
        }

        error = null;
        return items;
    }

    /// <summary>Windows and macOS file systems ignore case by default; Linux's do not.</summary>
    public static StringComparer PathComparer { get; } =
        OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;

    private static bool IsFullPath(string path)
    {
        try
        {
            return Path.IsPathFullyQualified(path);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static string Normalize(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    /// <summary>Whether <paramref name="path"/> is strictly below <paramref name="folder"/>.</summary>
    private static bool IsInside(string path, string folder)
    {
        var prefix = folder.EndsWith(Path.DirectorySeparatorChar) ? folder : folder + Path.DirectorySeparatorChar;
        return path.StartsWith(prefix, OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
    }
}
