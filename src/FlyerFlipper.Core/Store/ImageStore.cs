using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Core.Viewport;

namespace FlyerFlipper.Core.Store;

/// <inheritdoc cref="IImageStore{TImage}"/>
/// <remarks>
/// Decoding runs on the thread pool; every state change happens on the owning thread, which must have a
/// single-threaded <see cref="SynchronizationContext"/> (the UI thread) so async continuations return to it.
/// </remarks>
public sealed class ImageStore<TImage> : IImageStore<TImage>, IDisposable
    where TImage : class
{
    private readonly IImageCatalog _catalog;
    private readonly IViewportModeService _viewport;
    private readonly IImageLoader _loader;
    private readonly IImageProcessingPipeline _pipeline;
    private readonly IThumbnailService _thumbnails;
    private readonly IDisplayImageFactory<TImage> _factory;
    private readonly ImageStoreOptions _options;

    private Session _session;

    /// <summary>
    /// Processing generation: bumped whenever processor settings change. A slot produced under an older
    /// generation is stale and gets regenerated.
    /// </summary>
    private int _generation;

    private bool _disposed;

    public ImageStore(
        IImageCatalog catalog,
        IViewportModeService viewport,
        IImageLoader loader,
        IImageProcessingPipeline pipeline,
        IThumbnailService thumbnails,
        IDisplayImageFactory<TImage> factory,
        ImageStoreOptions? options = null)
    {
        _catalog = catalog;
        _viewport = viewport;
        _loader = loader;
        _pipeline = pipeline;
        _thumbnails = thumbnails;
        _factory = factory;
        _options = options ?? new ImageStoreOptions();

        _session = new Session(_catalog.Images);
        StartThumbnailPass(_session);
        _catalog.ImagesChanged += OnCatalogImagesChanged;
        _viewport.ModeChanged += OnViewportModeChanged;
        _viewport.CurrentImageChanged += OnViewportCurrentImageChanged;
        _pipeline.SettingsChanged += OnPipelineSettingsChanged;
        UpdateWindow();
    }

    public IReadOnlyList<ImageReference> Images => _session.Images;

    /// <summary>Bytes of thumbnail pixels held right now (for tests and diagnostics).</summary>
    public long ThumbnailBytesHeld => _session.ThumbnailBytes;

    public event EventHandler? ImagesReset;

    public event EventHandler<int>? ThumbnailChanged;

    public event EventHandler<int>? FullImageChanged;

    public ImageSlot<TImage> GetThumbnail(int index)
        => (uint)index < (uint)_session.Entries.Length ? _session.Entries[index].Thumbnail : ImageSlot<TImage>.NotLoaded;

    public ImageSlot<TImage> GetFullImage(int index)
        => (uint)index < (uint)_session.Entries.Length ? _session.Entries[index].Full : ImageSlot<TImage>.NotLoaded;

    public void SetVisibleRange(int first, int last)
    {
        var session = _session;
        var count = session.Entries.Length;
        if (last < first || count == 0)
        {
            (first, last) = (-1, -1);
        }
        else
        {
            first = Math.Clamp(first, 0, count - 1);
            last = Math.Clamp(last, first, count - 1);
        }

        if (first == session.VisibleFirst && last == session.VisibleLast)
        {
            return;
        }

        session.VisibleFirst = first;
        session.VisibleLast = last;
        PumpThumbnails(session);
    }

    private void OnCatalogImagesChanged(object? sender, EventArgs e)
    {
        var previous = _session;
        previous.Cancellation.Cancel();
        _session = new Session(_catalog.Images);

        ImagesReset?.Invoke(this, EventArgs.Empty);

        foreach (var entry in previous.Entries)
        {
            DisposeImage(entry.Thumbnail.Image);
            DisposeImage(entry.Full.Image);
        }

        // Not StartThumbnailPass: the grid may have started this session's pass above, by reporting what is visible.
        // Cancelling that would strand the thumbnails it is making, as the new pass sees them as being made already.
        PumpThumbnails(_session);
        UpdateWindow();
    }

    private void OnViewportModeChanged(object? sender, ViewportMode e) => UpdateWindow();

    private void OnViewportCurrentImageChanged(object? sender, EventArgs e)
    {
        UpdateWindow();

        // Without a reported visible range the current image is the centre of thumbnail work.
        if (_session.VisibleFirst < 0)
        {
            PumpThumbnails(_session);
        }
    }

    /// <summary>
    /// Processor settings changed: every processed image is stale. Reload the full-size window first
    /// (it has priority), then regenerate the held thumbnails, visible ones first (decision 30e).
    /// Current images stay visible until replaced.
    /// </summary>
    private void OnPipelineSettingsChanged(object? sender, EventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        _generation++;
        var session = _session;
        foreach (var index in session.WindowIndices.ToList())
        {
            _ = LoadFullAsync(session, index);
        }

        StartThumbnailPass(session);
    }

    // ---- Full-size sliding window -------------------------------------------------------------

    /// <summary>
    /// Reconciles the loaded full-size images with the viewport: current ± 1 in single mode, nothing otherwise.
    /// Safe to call in any event order — when the viewport has already moved to a catalog the store hasn't
    /// reset for yet, it waits for the catalog event.
    /// </summary>
    private void UpdateWindow()
    {
        var session = _session;
        if (_disposed || !ReferenceEquals(session.Images, _catalog.Images))
        {
            return;
        }

        var desired = new List<int>(3);
        var current = _viewport.CurrentIndex;
        if (_viewport.Mode == ViewportMode.Single && (uint)current < (uint)session.Entries.Length)
        {
            desired.Add(current); // loaded first
            if (current > 0)
            {
                desired.Add(current - 1);
            }

            if (current < session.Entries.Length - 1)
            {
                desired.Add(current + 1);
            }
        }

        foreach (var index in session.WindowIndices.Where(i => !desired.Contains(i)).ToList())
        {
            ReleaseFull(session, index);
        }

        foreach (var index in desired)
        {
            if (session.WindowIndices.Add(index))
            {
                _ = LoadFullAsync(session, index);
            }
        }
    }

    private void ReleaseFull(Session session, int index)
    {
        var entry = session.Entries[index];
        session.WindowIndices.Remove(index);
        entry.FullLoad?.Cancel();
        entry.FullLoad = null;

        SetFull(index, entry, ImageSlot<TImage>.NotLoaded);
    }

    /// <summary>Loads (or, if already loading/loaded, re-loads) the full-size image, superseding any earlier load.</summary>
    private async Task LoadFullAsync(Session session, int index)
    {
        var entry = session.Entries[index];
        entry.FullLoad?.Cancel();

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(session.Cancellation.Token);
        var generation = _generation;
        entry.FullLoad = cts;
        session.BeginFullLoad();
        SetFull(index, entry, ImageSlot<TImage>.Refreshing(entry.Full.Image));

        // A full-size decode is also the cheapest way to a missing or stale thumbnail.
        var wantThumbnail = entry.ThumbnailGeneration != generation;
        var token = cts.Token;

        try
        {
            var (full, thumbnail) = await Task.Run(
                () =>
                {
                    // Every buffer here is done with once copied into display images (decision 30g).
                    using var pixels = PixelMemory.BeginScope();
                    var processed = _pipeline.Process(ProcessedImage.FromSource(_loader.Load(entry.Reference, token)), token).Buffer;
                    var fullImage = _factory.Create(processed);
                    try
                    {
                        var thumbnailImage = wantThumbnail ? CreateThumbnail(processed) : default;
                        return (fullImage, thumbnailImage);
                    }
                    catch
                    {
                        DisposeImage(fullImage);
                        throw;
                    }
                },
                token);

            if (!IsLive(session) || entry.FullLoad != cts)
            {
                // Released, superseded by a newer load, or the folder changed while decoding.
                DisposeImage(full);
                DisposeImage(thumbnail.Image);
                return;
            }

            SetFull(index, entry, ImageSlot<TImage>.Ready(full));

            if (thumbnail.Image is not null)
            {
                OfferThumbnail(session, index, thumbnail.Image, thumbnail.Bytes, generation);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            if (IsLive(session) && entry.FullLoad == cts)
            {
                SetFull(index, entry, ImageSlot<TImage>.Failed(ImageLoadErrors.Describe(entry.Reference, ex)));
            }
        }
        finally
        {
            if (entry.FullLoad == cts)
            {
                entry.FullLoad = null;
            }

            session.EndFullLoad();
        }
    }

    private void SetFull(int index, Entry entry, ImageSlot<TImage> slot)
    {
        var previous = entry.Full;
        entry.Full = slot;
        FullImageChanged?.Invoke(this, index);

        if (!ReferenceEquals(previous.Image, slot.Image))
        {
            DisposeImage(previous.Image);
        }
    }

    // ---- Background thumbnails (decision 30) ---------------------------------------------------

    /// <summary>Cancels any running thumbnail pass and starts one for the current generation.</summary>
    private void StartThumbnailPass(Session session)
    {
        session.ThumbnailPass?.Cancellation.Cancel();
        session.ThumbnailPass = null;
        PumpThumbnails(session);
    }

    /// <summary>
    /// Makes sure the pass for the current generation has its full complement of workers. Workers exit when
    /// there is nothing left to do, so anything that can create work (a new range, a new generation) calls this.
    /// </summary>
    private void PumpThumbnails(Session session)
    {
        if (!IsLive(session) || session.Entries.Length == 0)
        {
            return;
        }

        var pass = session.ThumbnailPass;
        if (pass is null || pass.Generation != _generation)
        {
            pass?.Cancellation.Cancel();
            pass = new ThumbnailPass(CancellationTokenSource.CreateLinkedTokenSource(session.Cancellation.Token), _generation);
            session.ThumbnailPass = pass;
        }

        // Count first: a worker with nothing to do finishes synchronously, so `while (Workers < max)` would spin.
        var missing = Math.Max(1, _options.MaxConcurrentThumbnailLoads) - pass.Workers;
        for (var i = 0; i < missing; i++)
        {
            pass.Workers++;
            _ = ThumbnailWorkerAsync(session, pass);
        }
    }

    private async Task ThumbnailWorkerAsync(Session session, ThumbnailPass pass)
    {
        var token = pass.Cancellation.Token;
        var generation = pass.Generation;
        try
        {
            while (true)
            {
                // Full-size window loads (what the user is looking at) go first.
                await session.WaitForFullLoadsIdleAsync(token);

                var index = PickNextThumbnail(session, generation);
                if (index < 0)
                {
                    return;
                }

                var entry = session.Entries[index];
                entry.ThumbnailInFlight = generation;
                session.ThumbnailsInFlight++;
                SetThumbnail(session, index, ImageSlot<TImage>.Refreshing(entry.Thumbnail.Image));
                try
                {
                    var thumbnail = await Task.Run(
                        () =>
                        {
                            // Every buffer here is done with once copied into the display image (decision 30g).
                            using var pixels = PixelMemory.BeginScope();

                            // Reduced-size decode (decision 30d): never smaller than the thumbnail itself.
                            var source = _loader.LoadAtLeast(entry.Reference, _options.ThumbnailMaxEdge, token);
                            token.ThrowIfCancellationRequested();
                            return CreateThumbnail(_pipeline.Process(ProcessedImage.FromSource(source, _options.ThumbnailMaxEdge), token).Buffer);
                        },
                        token);

                    if (!IsLive(session) || token.IsCancellationRequested)
                    {
                        DisposeImage(thumbnail.Image);
                        return;
                    }

                    OfferThumbnail(session, index, thumbnail.Image, thumbnail.Bytes, generation);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    if (IsLive(session) && generation == _generation && entry.ThumbnailGeneration != generation)
                    {
                        StoreThumbnail(session, index, ImageSlot<TImage>.Failed(ImageLoadErrors.Describe(entry.Reference, ex)), 0, generation);
                    }
                }
                finally
                {
                    if (entry.ThumbnailInFlight == generation)
                    {
                        entry.ThumbnailInFlight = -1;
                    }

                    session.ThumbnailsInFlight--;
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Folder replaced, settings changed (a newer pass took over), or store disposed.
        }
        finally
        {
            pass.Workers--;
        }
    }

    /// <summary>
    /// The next thumbnail to make, or -1 (decision 30b, e): visible ones, then nearby ones (ahead before
    /// behind), then held ones that are stale, nearest first, then new ones nearest first while they fit
    /// under the cap.
    /// </summary>
    private int PickNextThumbnail(Session session, int generation)
    {
        var entries = session.Entries;
        var (first, last) = Anchor(session);
        var reach = Reach(first, last);

        for (var i = first; i <= last; i++)
        {
            if (NeedsWork(entries[i], generation))
            {
                return i;
            }
        }

        for (var d = 1; d <= reach; d++)
        {
            if (last + d < entries.Length && NeedsWork(entries[last + d], generation))
            {
                return last + d;
            }

            if (first - d >= 0 && NeedsWork(entries[first - d], generation))
            {
                return first - d;
            }
        }

        var held = Nearest(session, first, last, reach, e => e.ThumbnailGeneration >= 0 && NeedsWork(e, generation));
        if (held >= 0)
        {
            return held;
        }

        var next = Nearest(session, first, last, reach, e => NeedsWork(e, generation));
        return next >= 0 && (HasRoomForAnother(session) || CanSwapIn(session, next, first, last)) ? next : -1;
    }

    /// <summary>
    /// Whether a new thumbnail at <paramref name="index"/> may take the place of held ones farther from view,
    /// which <see cref="EvictOverCap"/> then drops: after a scroll, the nearest thumbnails displace the far ones
    /// left over from before. There must be more of those farther ones than thumbnails already being made, as
    /// each of those may displace one too. Every swap moves the held set nearer, so this always settles.
    /// </summary>
    private static bool CanSwapIn(Session session, int index, int first, int last)
    {
        var distance = Distance(index, first, last);
        var farther = 0;
        var entries = session.Entries;
        for (var i = 0; i < entries.Length; i++)
        {
            if (entries[i].Thumbnail.Image is not null && entries[i].ThumbnailInFlight < 0 && Distance(i, first, last) > distance
                && ++farther > session.ThumbnailsInFlight)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The first index outside the nearby window, nearest the visible range first, that matches.</summary>
    private static int Nearest(Session session, int first, int last, int reach, Func<Entry, bool> match)
    {
        var entries = session.Entries;
        for (var d = reach + 1; first - d >= 0 || last + d < entries.Length; d++)
        {
            if (last + d < entries.Length && match(entries[last + d]))
            {
                return last + d;
            }

            if (first - d >= 0 && match(entries[first - d]))
            {
                return first - d;
            }
        }

        return -1;
    }

    /// <summary>
    /// Whether one more background thumbnail fits under the cap, counting the ones already being made at the
    /// average size of those held. Filling stops here, so it never has to drop anything itself.
    /// </summary>
    private bool HasRoomForAnother(Session session)
    {
        var average = session.ThumbnailsHeld == 0 ? 0 : session.ThumbnailBytes / session.ThumbnailsHeld;
        return session.ThumbnailBytes + ((session.ThumbnailsInFlight + 1) * average) <= _options.ThumbnailCacheBytes;
    }

    private static bool NeedsWork(Entry entry, int generation)
        => entry.ThumbnailGeneration != generation && entry.ThumbnailInFlight != generation;

    /// <summary>The visible range, or the current image while no view has reported one.</summary>
    private (int First, int Last) Anchor(Session session)
    {
        if (session.VisibleFirst >= 0)
        {
            return (session.VisibleFirst, session.VisibleLast);
        }

        var current = _viewport.CurrentIndex;
        current = (uint)current < (uint)session.Entries.Length ? current : 0;
        return (current, current);
    }

    /// <summary>How far either side of the visible range counts as nearby: whole screens of it.</summary>
    private int Reach(int first, int last) => (last - first + 1) * Math.Max(0, _options.ThumbnailPrefetchScreens);

    private static int Distance(int index, int first, int last)
        => index < first ? first - index : index > last ? index - last : 0;

    /// <summary>
    /// Stores a thumbnail produced under <paramref name="generation"/>, unless that generation is outdated
    /// or this entry already has one for it (then it is discarded).
    /// </summary>
    private void OfferThumbnail(Session session, int index, TImage thumbnail, long bytes, int generation)
    {
        var entry = session.Entries[index];
        if (generation != _generation || entry.ThumbnailGeneration == generation)
        {
            DisposeImage(thumbnail);
            return;
        }

        StoreThumbnail(session, index, ImageSlot<TImage>.Ready(thumbnail), bytes, generation);
        EvictOverCap(session, index);
    }

    /// <summary>Records a finished (Ready or Failed) thumbnail and keeps the byte count in step.</summary>
    private void StoreThumbnail(Session session, int index, ImageSlot<TImage> slot, long bytes, int generation)
    {
        var entry = session.Entries[index];
        AdjustHeld(session, entry, slot.Image is null ? 0 : bytes);
        entry.ThumbnailGeneration = generation;
        SetThumbnail(session, index, slot);
    }

    /// <summary>
    /// While over the cap, drops the held thumbnail farthest from the visible range (decision 30c). It never
    /// drops a visible or nearby one, or one nearer than the thumbnail just added, so filling and dropping
    /// cannot chase each other.
    /// </summary>
    private void EvictOverCap(Session session, int added)
    {
        var entries = session.Entries;
        var (first, last) = Anchor(session);
        var reach = Reach(first, last);
        var floor = Math.Max(reach, Distance(added, first, last));

        while (session.ThumbnailBytes > _options.ThumbnailCacheBytes)
        {
            var victim = -1;
            var farthest = floor;
            for (var i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];
                var distance = Distance(i, first, last);
                if (distance > farthest && entry.Thumbnail.Image is not null && entry.ThumbnailInFlight < 0)
                {
                    victim = i;
                    farthest = distance;
                }
            }

            if (victim < 0)
            {
                return; // only visible, nearby or nearer thumbnails are left: go over rather than thrash
            }

            var dropped = entries[victim];
            AdjustHeld(session, dropped, 0);
            dropped.ThumbnailGeneration = -1;
            SetThumbnail(session, victim, ImageSlot<TImage>.NotLoaded);
        }
    }

    private static void AdjustHeld(Session session, Entry entry, long bytes)
    {
        session.ThumbnailBytes += bytes - entry.ThumbnailBytes;
        session.ThumbnailsHeld += (bytes > 0 ? 1 : 0) - (entry.ThumbnailBytes > 0 ? 1 : 0);
        entry.ThumbnailBytes = bytes;
    }

    private void SetThumbnail(Session session, int index, ImageSlot<TImage> slot)
    {
        var entry = session.Entries[index];
        var previous = entry.Thumbnail;
        entry.Thumbnail = slot;
        ThumbnailChanged?.Invoke(this, index);

        if (!ReferenceEquals(previous.Image, slot.Image))
        {
            DisposeImage(previous.Image);
        }
    }

    // ---- Helpers --------------------------------------------------------------------------------

    /// <summary>Thumbnail of an already-processed buffer, with the bytes its pixels take. Background thread.</summary>
    private (TImage Image, long Bytes) CreateThumbnail(ImageBuffer processed)
    {
        var buffer = _thumbnails.CreateThumbnail(processed, _options.ThumbnailMaxEdge);
        return (_factory.Create(buffer), (long)buffer.Stride * buffer.Height);
    }

    private bool IsLive(Session session) => !_disposed && ReferenceEquals(session, _session);

    private static void DisposeImage(TImage? image) => (image as IDisposable)?.Dispose();

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _catalog.ImagesChanged -= OnCatalogImagesChanged;
        _viewport.ModeChanged -= OnViewportModeChanged;
        _viewport.CurrentImageChanged -= OnViewportCurrentImageChanged;
        _pipeline.SettingsChanged -= OnPipelineSettingsChanged;
        _session.Cancellation.Cancel();

        foreach (var entry in _session.Entries)
        {
            DisposeImage(entry.Thumbnail.Image);
            DisposeImage(entry.Full.Image);
        }
    }

    private sealed class Entry(ImageReference reference)
    {
        public ImageReference Reference { get; } = reference;

        public ImageSlot<TImage> Thumbnail { get; set; }

        /// <summary>Generation the thumbnail slot's Ready/Failed result belongs to; -1 before the first one or once dropped.</summary>
        public int ThumbnailGeneration { get; set; } = -1;

        /// <summary>Generation a background worker is making this thumbnail for; -1 when none is.</summary>
        public int ThumbnailInFlight { get; set; } = -1;

        /// <summary>Bytes of the held thumbnail's pixels; 0 when none is held.</summary>
        public long ThumbnailBytes { get; set; }

        public ImageSlot<TImage> Full { get; set; }

        /// <summary>Cancellation for the in-flight full-size load; identifies which load is current.</summary>
        public CancellationTokenSource? FullLoad { get; set; }
    }

    /// <summary>The thumbnail workers of one generation; replaced when processor settings change.</summary>
    private sealed class ThumbnailPass(CancellationTokenSource cancellation, int generation)
    {
        public CancellationTokenSource Cancellation { get; } = cancellation;

        public int Generation { get; } = generation;

        public int Workers { get; set; }
    }

    /// <summary>Everything belonging to one catalog snapshot; replaced wholesale when the folder changes.</summary>
    private sealed class Session(IReadOnlyList<ImageReference> images)
    {
        private int _activeFullLoads;
        private TaskCompletionSource? _fullLoadsIdle;

        public IReadOnlyList<ImageReference> Images { get; } = images;

        public Entry[] Entries { get; } = images.Select(static r => new Entry(r)).ToArray();

        // Not disposed: linked load sources may still unregister from it after a folder change.
        public CancellationTokenSource Cancellation { get; } = new();

        public ThumbnailPass? ThumbnailPass { get; set; }

        /// <summary>The visible range a view reported (inclusive); -1 when none has.</summary>
        public int VisibleFirst { get; set; } = -1;

        public int VisibleLast { get; set; } = -1;

        public long ThumbnailBytes { get; set; }

        public int ThumbnailsHeld { get; set; }

        public int ThumbnailsInFlight { get; set; }

        /// <summary>Indices in the full-size window (loading, ready, or failed).</summary>
        public HashSet<int> WindowIndices { get; } = [];

        public void BeginFullLoad() => _activeFullLoads++;

        public void EndFullLoad()
        {
            if (--_activeFullLoads == 0 && _fullLoadsIdle is { } idle)
            {
                _fullLoadsIdle = null;
                idle.TrySetResult();
            }
        }

        public Task WaitForFullLoadsIdleAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_activeFullLoads == 0)
            {
                return Task.CompletedTask;
            }

            // Asynchronous continuations: waiting workers must not resume inside EndFullLoad's caller.
            _fullLoadsIdle ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            return _fullLoadsIdle.Task.WaitAsync(cancellationToken);
        }
    }
}
