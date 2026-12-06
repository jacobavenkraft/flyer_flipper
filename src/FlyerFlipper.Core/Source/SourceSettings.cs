using System.Text.Json.Serialization;
using FlyerFlipper.Core.Export;

namespace FlyerFlipper.Core.Source;

/// <summary>
/// The source-selection options (decision 29): which images in the chosen folder are loaded. One global
/// setting, persisted as <c>AppSettings.Source</c>; the folder itself is <c>AppSettings.LastFolder</c>.
/// </summary>
/// <remarks>
/// Positional on purpose: the source-generated (AOT) serializer sets init-only properties to default(T)
/// when the file leaves them out, losing their initializers, but it honours constructor parameter defaults.
/// Equality compares <see cref="Formats"/> by content, so an unchanged selection is recognised as unchanged.
/// </remarks>
/// <param name="IncludeSubfolders">Whether images in subfolders are loaded too.</param>
/// <param name="Formats">The formats to load; null means all of them. Empty means none.</param>
/// <param name="NameWildcard">File-name wildcards, <c>;</c>/<c>,</c>-separated; blank means <c>*</c>.</param>
public sealed record SourceSettings(
    bool IncludeSubfolders = false,
    IReadOnlyList<ImageFileFormat>? Formats = null,
    string NameWildcard = ImageSourceQuery.DefaultNameWildcard)
{
    /// <summary>The checked formats, in the usual order; all of them when <see cref="Formats"/> is null.</summary>
    /// <remarks>Derived from <see cref="Formats"/>, so not saved: it only repeated it in <c>settings.json</c>.</remarks>
    [JsonIgnore]
    public IReadOnlyList<ImageFileFormat> SelectedFormats => Formats ?? ImageFileFormats.All;

    /// <summary>
    /// Settings read from disk, or typed, may hold anything: unknown formats are dropped, duplicates removed and
    /// the rest put in the usual order; a blank name wildcard becomes <c>*</c>.
    /// </summary>
    public SourceSettings Normalized() => this with
    {
        Formats = ImageFileFormats.All.Where(f => SelectedFormats.Contains(f)).ToArray(),
        NameWildcard = string.IsNullOrWhiteSpace(NameWildcard) ? ImageSourceQuery.DefaultNameWildcard : NameWildcard.Trim(),
    };

    /// <summary>The query that loads <paramref name="rootPath"/> with these options.</summary>
    public ImageSourceQuery ToQuery(string rootPath)
        => new(rootPath, IncludeSubfolders, SourceFormats.ToWildcard(SelectedFormats), NameWildcard);

    public bool Equals(SourceSettings? other)
        => other is not null
           && IncludeSubfolders == other.IncludeSubfolders
           && SelectedFormats.SequenceEqual(other.SelectedFormats)
           && string.Equals(NameWildcard, other.NameWildcard, StringComparison.Ordinal);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(IncludeSubfolders);
        foreach (var format in SelectedFormats)
        {
            hash.Add(format);
        }

        hash.Add(NameWildcard, StringComparer.Ordinal);
        return hash.ToHashCode();
    }
}

/// <summary>How a set of checked formats is shown and turned into a format wildcard (decision 29b).</summary>
public static class SourceFormats
{
    /// <summary>Shown in place of the list when no format is checked.</summary>
    public const string NoneText = "None";

    /// <summary>The short label for <paramref name="format"/> in the Formats drop-down.</summary>
    public static string ShortName(ImageFileFormat format) => format switch
    {
        ImageFileFormat.Jpeg => "JPG",
        ImageFileFormat.Png => "PNG",
        ImageFileFormat.Bmp => "BMP",
        ImageFileFormat.Webp => "WebP",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
    };

    /// <summary>The checked formats comma-separated, in the usual order, or <see cref="NoneText"/>.</summary>
    public static string DisplayText(IEnumerable<ImageFileFormat> formats)
    {
        var names = ImageFileFormats.All.Where(formats.Contains).Select(ShortName).ToArray();
        return names.Length == 0 ? NoneText : string.Join(", ", names);
    }

    /// <summary>
    /// The format wildcard selecting <paramref name="formats"/>, every extension of each (JPG gives
    /// <c>*.jpg;*.jpeg</c>). No formats give an empty wildcard, which selects nothing.
    /// </summary>
    public static string ToWildcard(IEnumerable<ImageFileFormat> formats)
        => string.Join(';', ImageFileFormats.All.Where(formats.Contains).SelectMany(ImageFileFormats.Extensions).Select(e => "*" + e));
}
