using System.Text.Json.Serialization;

namespace FlyerFlipper.Core.Settings;

/// <summary>
/// Thumbnail tuning, set only by editing <c>settings.json</c> (no option in the app). The app always writes this
/// section, with the values in effect, so it is there to find and edit; a value the user set is kept.
/// </summary>
public sealed record ThumbnailSettings
{
    /// <summary>Memory the held thumbnails may use, in MB (<c>ImageStoreOptions.ThumbnailCacheBytes</c>). Null: the default.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? CacheMegabytes { get; init; }
}
