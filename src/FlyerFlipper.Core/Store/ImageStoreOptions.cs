namespace FlyerFlipper.Core.Store;

public sealed record ImageStoreOptions
{
    /// <summary>Longest edge, in pixels, of generated thumbnails.</summary>
    public int ThumbnailMaxEdge { get; init; } = 256;

    /// <summary>Background thumbnail decodes allowed at once.</summary>
    public int MaxConcurrentThumbnailLoads { get; init; } = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);

    /// <summary>
    /// Memory the held thumbnails may use (decision 30c): about 1,300 256-px flyer thumbnails at the default.
    /// Background filling stops short of it; on-screen and nearby work may go past it, and then the
    /// thumbnails farthest from the visible range are dropped.
    /// </summary>
    public long ThumbnailCacheBytes { get; init; } = 256L * 1024 * 1024;

    /// <summary>
    /// How many screens of thumbnails either side of the visible range count as "nearby": made right after
    /// the visible ones and never dropped to make room (decision 30b).
    /// </summary>
    public int ThumbnailPrefetchScreens { get; init; } = 1;
}
