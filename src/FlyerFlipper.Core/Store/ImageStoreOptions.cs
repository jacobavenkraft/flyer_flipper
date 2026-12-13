using FlyerFlipper.Core.Settings;

namespace FlyerFlipper.Core.Store;

public sealed record ImageStoreOptions
{
    /// <summary>The default for <see cref="ThumbnailCacheBytes"/>, in MB.</summary>
    public const int DefaultCacheMegabytes = 256;

    /// <summary>The largest cache <c>settings.json</c> may ask for, in MB; larger values are capped to it.</summary>
    public const int MaxCacheMegabytes = 16 * 1024;

    /// <summary>Longest edge, in pixels, of generated thumbnails.</summary>
    public int ThumbnailMaxEdge { get; init; } = 256;

    /// <summary>Background thumbnail decodes allowed at once.</summary>
    public int MaxConcurrentThumbnailLoads { get; init; } = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);

    /// <summary>
    /// Memory the held thumbnails may use (decision 30c): 256 MB by default, about 1,365 portrait-flyer thumbnails
    /// (about 192×256 px at 4 bytes a pixel). Settable in <c>settings.json</c>
    /// (<see cref="ThumbnailSettings.CacheMegabytes"/>). Background filling stops short of it; on-screen and nearby
    /// work may go past it, and then the thumbnails farthest from the visible range are dropped.
    /// </summary>
    public long ThumbnailCacheBytes { get; init; } = DefaultCacheMegabytes * 1024L * 1024;

    /// <summary>
    /// How many screens of thumbnails either side of the visible range count as "nearby": made right after
    /// the visible ones and never dropped to make room (decision 30b).
    /// </summary>
    public int ThumbnailPrefetchScreens { get; init; } = 1;

    /// <summary>
    /// The defaults, with what <c>settings.json</c> sets. A missing, zero or negative value keeps the default; a
    /// value over <see cref="MaxCacheMegabytes"/> is capped to it.
    /// </summary>
    public static ImageStoreOptions From(ThumbnailSettings? settings)
        => settings?.CacheMegabytes is int megabytes and > 0
            ? new ImageStoreOptions { ThumbnailCacheBytes = Math.Min(megabytes, MaxCacheMegabytes) * 1024L * 1024 }
            : new ImageStoreOptions();
}
