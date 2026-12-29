using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Core.Store;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.Tests.TestSupport;
using Moq;

namespace FlyerFlipper.Tests.Store;

public class ImageStoreTests
{
    private const int ThumbnailEdge = 100;

    /// <summary>Real catalog + viewport over a mocked source, as the app composes them.</summary>
    private sealed class Fixture : IDisposable
    {
        private readonly Mock<IImageSource> _source = new();
        private IReadOnlyList<ImageReference> _images = [];

        public Fixture(int maxConcurrentThumbnails = 2, params IImageProcessor[] processors)
            : this(new ImageStoreOptions { ThumbnailMaxEdge = ThumbnailEdge, MaxConcurrentThumbnailLoads = maxConcurrentThumbnails }, processors)
        {
        }

        public Fixture(ImageStoreOptions options, params IImageProcessor[] processors)
        {
            _source.Setup(s => s.Enumerate(It.IsAny<ImageSourceQuery>(), It.IsAny<CancellationToken>())).Returns(() => _images);
            Catalog = new ImageCatalog(_source.Object);
            Viewport = new ViewportModeService(Catalog);
            Store = new ImageStore<FakeDisplayImage>(
                Catalog,
                Viewport,
                Loader,
                new ImageProcessingPipeline(processors),
                new FakeThumbnailService(),
                Factory,
                options);
        }

        public ImageCatalog Catalog { get; }

        public ViewportModeService Viewport { get; }

        public GatedImageLoader Loader { get; } = new();

        public FakeDisplayImageFactory Factory { get; } = new();

        public ImageStore<FakeDisplayImage> Store { get; }

        public ImageReference this[int index] => Catalog.Images[index];

        /// <summary>Image references for the next folder, so gates can be set before it loads.</summary>
        public static ImageReference[] References(int count, string folder = "flyers")
            => Enumerable.Range(0, count).Select(i => new ImageReference(TestPaths.File(folder, $"image{i:D2}.png"))).ToArray();

        public Task LoadFolderAsync(IReadOnlyList<ImageReference> images)
        {
            _images = images;
            return Catalog.LoadAsync(new ImageSourceQuery(TestPaths.Folder("flyers")));
        }

        public Task LoadFolderAsync(int count) => LoadFolderAsync(References(count));

        public Task AllThumbnailsSettledAsync() => SingleThreadedContext.WaitUntilAsync(
            () => Enumerable.Range(0, Store.Images.Count).All(i => Store.GetThumbnail(i).State is ImageLoadState.Ready or ImageLoadState.Failed));

        public int[] FullIndices(ImageLoadState state)
            => Enumerable.Range(0, Store.Images.Count).Where(i => Store.GetFullImage(i).State == state).ToArray();

        public void Dispose()
        {
            Store.Dispose();
            Viewport.Dispose();
        }
    }

    [Fact]
    public void EnteringFolder_GeneratesThumbnailsForEveryImage_AndNoFullImagesInGridMode() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture();
        var resets = 0;
        f.Store.ImagesReset += (_, _) => resets++;

        await f.LoadFolderAsync(5);
        await f.AllThumbnailsSettledAsync();

        Assert.Equal(1, resets);
        Assert.Equal(f.Catalog.Images, f.Store.Images);
        for (var i = 0; i < 5; i++)
        {
            var thumbnail = f.Store.GetThumbnail(i);
            Assert.Equal(ImageLoadState.Ready, thumbnail.State);
            Assert.Equal((100, 75), (thumbnail.Image!.Width, thumbnail.Image.Height));
            Assert.Equal(1, f.Loader.Started(f[i]));
        }

        Assert.Empty(f.FullIndices(ImageLoadState.Ready));
        Assert.Empty(f.FullIndices(ImageLoadState.Loading));
    });

    [Fact]
    public void SingleMode_LoadsCurrentAndBothNeighbours_AtFullSize() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture();
        await f.LoadFolderAsync(5);
        await f.AllThumbnailsSettledAsync();

        f.Viewport.ShowSingle(2);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);

        Assert.Equal([1, 2, 3], f.FullIndices(ImageLoadState.Ready));
        var full = f.Store.GetFullImage(2).Image!;
        Assert.Equal((GatedImageLoader.Width, GatedImageLoader.Height), (full.Width, full.Height));
    });

    [Theory]
    [InlineData(0, new[] { 0, 1 })]
    [InlineData(4, new[] { 3, 4 })]
    public void SingleMode_AtEnds_LoadsOnlyExistingNeighbour(int index, int[] expected) => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture();
        await f.LoadFolderAsync(5);

        f.Viewport.ShowSingle(index);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == expected.Length);

        Assert.Equal(expected, f.FullIndices(ImageLoadState.Ready));
    });

    [Fact]
    public void Navigating_SlidesWindow_ReusingRetainedImages_AndReleasingTheRest() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture();
        await f.LoadFolderAsync(6);
        await f.AllThumbnailsSettledAsync();
        f.Viewport.ShowSingle(2);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);
        var released = f.Store.GetFullImage(1).Image!;
        var kept = f.Store.GetFullImage(3).Image!;

        f.Viewport.MoveNext();
        await SingleThreadedContext.WaitUntilAsync(() => f.Store.GetFullImage(4).State == ImageLoadState.Ready);

        Assert.Equal([2, 3, 4], f.FullIndices(ImageLoadState.Ready));
        Assert.Equal(ImageLoadState.NotLoaded, f.Store.GetFullImage(1).State);
        Assert.True(released.IsDisposed);
        Assert.Same(kept, f.Store.GetFullImage(3).Image);
        Assert.False(kept.IsDisposed);
        Assert.Equal(2, f.Loader.Started(f[3])); // thumbnail + first full load; not reloaded on slide
    });

    [Fact]
    public void ReturningToGrid_ReleasesAllFullImages_ButKeepsThumbnails() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture();
        await f.LoadFolderAsync(3);
        await f.AllThumbnailsSettledAsync();
        f.Viewport.ShowSingle(1);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);
        var fullImages = Enumerable.Range(0, 3).Select(i => f.Store.GetFullImage(i).Image!).ToList();

        f.Viewport.ShowGrid();

        Assert.Empty(f.FullIndices(ImageLoadState.Ready));
        Assert.All(fullImages, image => Assert.True(image.IsDisposed));
        Assert.All(Enumerable.Range(0, 3), i => Assert.False(f.Store.GetThumbnail(i).Image!.IsDisposed));
    });

    [Fact]
    public void ReleasedImage_IsStillAliveWhileItsChangeEventIsRaised() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture();
        await f.LoadFolderAsync(3);
        f.Viewport.ShowSingle(1);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);
        var displayed = f.Store.GetFullImage(1).Image!;
        bool? disposedDuringEvent = null;
        f.Store.FullImageChanged += (_, index) =>
        {
            if (index == 1)
            {
                disposedDuringEvent = displayed.IsDisposed;
            }
        };

        f.Viewport.ShowGrid();

        Assert.False(disposedDuringEvent);
        Assert.True(displayed.IsDisposed);
    });

    [Fact]
    public void LoadFinishingAfterRelease_IsDiscardedAndDisposed() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture();
        var images = Fixture.References(3);
        await f.LoadFolderAsync(images);
        await f.AllThumbnailsSettledAsync();
        f.Loader.Close(images[1]);

        f.Viewport.ShowSingle(1);
        await SingleThreadedContext.WaitUntilAsync(() => f.Loader.Started(images[1]) == 2);
        f.Viewport.ShowGrid();
        f.Loader.Open(images[1]);
        await Task.Delay(100);

        Assert.Equal(ImageLoadState.NotLoaded, f.Store.GetFullImage(1).State);
        Assert.All(f.Factory.Created.Where(i => i.Width == GatedImageLoader.Width), i => Assert.True(i.IsDisposed));
    });

    [Fact]
    public void FullSizeLoads_TakePriorityOverBackgroundThumbnails() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(maxConcurrentThumbnails: 1);
        var images = Fixture.References(8);
        f.Loader.Close(images[0]); // the single thumbnail worker is stuck on image 0
        f.Loader.Close(images[6]); // the current full-size image stays loading
        await f.LoadFolderAsync(images);
        await SingleThreadedContext.WaitUntilAsync(() => f.Loader.Started(images[0]) == 1);

        f.Viewport.ShowSingle(6);
        f.Loader.Open(images[0]); // worker is free, but a full-size load is still active
        await SingleThreadedContext.WaitUntilAsync(() => f.Store.GetThumbnail(0).State == ImageLoadState.Ready);
        await Task.Delay(100);

        Assert.Equal(0, f.Loader.Started(images[1]));

        f.Loader.Open(images[6]);
        await f.AllThumbnailsSettledAsync();
        Assert.Equal(1, f.Loader.Started(images[1]));
    });

    [Fact]
    public void FullSizeLoad_ProducesMissingThumbnail_SoItIsNotDecodedAgain() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(maxConcurrentThumbnails: 1);
        var images = Fixture.References(6);
        f.Loader.Close(images[0]);
        await f.LoadFolderAsync(images);
        await SingleThreadedContext.WaitUntilAsync(() => f.Loader.Started(images[0]) == 1);

        f.Viewport.ShowSingle(4); // window 3, 4, 5 — none have thumbnails yet
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);

        Assert.Equal(ImageLoadState.Ready, f.Store.GetThumbnail(4).State);
        Assert.Equal((100, 75), (f.Store.GetThumbnail(4).Image!.Width, f.Store.GetThumbnail(4).Image!.Height));

        f.Loader.Open(images[0]);
        await f.AllThumbnailsSettledAsync();
        Assert.Equal(1, f.Loader.Started(images[3]));
        Assert.Equal(1, f.Loader.Started(images[4]));
        Assert.Equal(1, f.Loader.Started(images[5]));
    });

    /// <summary>As the grid does. With no more images than workers, all are under way before the store starts its own pass.</summary>
    [Fact]
    public void ASmallFolder_WhoseVisibleRangeIsReportedDuringTheReset_GetsItsThumbnails() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(maxConcurrentThumbnails: 4);
        f.Store.ImagesReset += (_, _) => f.Store.SetVisibleRange(0, 1);

        await f.LoadFolderAsync(2);
        await f.AllThumbnailsSettledAsync();

        Assert.All(Enumerable.Range(0, 2), i => Assert.Equal(ImageLoadState.Ready, f.Store.GetThumbnail(i).State));
    });

    [Fact]
    public void DecodeFailure_MarksThumbnailAndFullImageFailed() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture();
        var images = Fixture.References(3);
        f.Loader.Failing[images[1].FullPath] = true;
        await f.LoadFolderAsync(images);
        await f.AllThumbnailsSettledAsync();

        f.Viewport.ShowSingle(1);
        // Its neighbours load at the same time, and can finish after it.
        await SingleThreadedContext.WaitUntilAsync(
            () => f.Store.GetFullImage(1).State == ImageLoadState.Failed && f.Store.GetFullImage(2).State == ImageLoadState.Ready);

        Assert.Equal(ImageLoadState.Failed, f.Store.GetThumbnail(1).State);
        Assert.Contains("image01.png", f.Store.GetThumbnail(1).Error);
        Assert.Contains("image01.png", f.Store.GetFullImage(1).Error);
        Assert.Null(f.Store.GetFullImage(1).Image);
        Assert.Equal(ImageLoadState.Ready, f.Store.GetFullImage(2).State);
    });

    [Fact]
    public void NewFolder_ResetsSlots_CancelsWork_AndDisposesPreviousImages() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(maxConcurrentThumbnails: 1);
        var first = Fixture.References(8, "first");
        f.Loader.Close(first[1]); // leave the first folder's thumbnail generation unfinished
        await f.LoadFolderAsync(first);
        await SingleThreadedContext.WaitUntilAsync(() => f.Loader.Started(first[1]) == 1);
        f.Viewport.ShowSingle(3);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);
        var oldImages = f.Factory.Created.ToList();
        var resetImagesCount = -1;
        f.Store.ImagesReset += (_, _) => resetImagesCount = f.Store.Images.Count;

        var second = Fixture.References(2, "second");
        await f.LoadFolderAsync(second);
        f.Loader.Open(first[1]);
        await f.AllThumbnailsSettledAsync();
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 2);

        Assert.Equal(2, resetImagesCount);
        Assert.Equal(second, f.Store.Images);
        Assert.All(oldImages, image => Assert.True(image.IsDisposed));
        // Window was 2–4 and the only worker was stuck on 1, so 5–7 were never started — and never will be.
        Assert.Equal(0, f.Loader.Started(first[5]) + f.Loader.Started(first[6]) + f.Loader.Started(first[7]));
        Assert.Equal([0, 1], f.FullIndices(ImageLoadState.Ready)); // still single mode: new first image + neighbour
    });

    // ---- Pipeline (Slice 4b) ---------------------------------------------------------------------

    [Fact]
    public void Pipeline_RunsExactlyOncePerDecode_ForThumbnailsAndFullSizeLoads() => SingleThreadedContext.Run(async () =>
    {
        var probe = new Pipeline.RecordingProcessor("probe");
        using var f = new Fixture(maxConcurrentThumbnails: 2, probe);
        await f.LoadFolderAsync(5);
        await f.AllThumbnailsSettledAsync();

        Assert.All(Enumerable.Range(0, 5), i => Assert.Equal(1, probe.CallsFor(f[i].FileName)));

        f.Viewport.ShowSingle(2);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);

        Assert.Equal([1, 2, 2, 2, 1], Enumerable.Range(0, 5).Select(i => probe.CallsFor(f[i].FileName)));
        Assert.All(Enumerable.Range(0, 5), i => Assert.Equal(f.Loader.Started(f[i]), probe.CallsFor(f[i].FileName)));
    });

    [Fact]
    public void Pipeline_RunsOnce_WhenFullSizeLoadAlsoProducesTheThumbnail() => SingleThreadedContext.Run(async () =>
    {
        var probe = new Pipeline.RecordingProcessor("probe");
        using var f = new Fixture(maxConcurrentThumbnails: 1, probe);
        var images = Fixture.References(6);
        f.Loader.Close(images[0]);
        await f.LoadFolderAsync(images);
        await SingleThreadedContext.WaitUntilAsync(() => f.Loader.Started(images[0]) == 1);

        f.Viewport.ShowSingle(4);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);
        f.Loader.Open(images[0]);
        await f.AllThumbnailsSettledAsync();

        Assert.Equal(1, probe.CallsFor(images[4].FileName));
    });

    [Fact]
    public void PipelineOutput_IsWhatBothThumbnailsAndFullSizeImagesShow() => SingleThreadedContext.Run(async () =>
    {
        // Stands in for a real processor: turns every 400x300 decode into 120x60.
        var reshape = new Pipeline.RecordingProcessor("reshape", image => image with { Buffer = Pipeline.TestImages.Buffer(120, 60) });
        using var f = new Fixture(maxConcurrentThumbnails: 2, reshape);
        await f.LoadFolderAsync(3);
        await f.AllThumbnailsSettledAsync();
        f.Viewport.ShowSingle(1);
        await SingleThreadedContext.WaitUntilAsync(() => f.Store.GetFullImage(1).State == ImageLoadState.Ready);

        var thumbnail = f.Store.GetThumbnail(1).Image!;
        var full = f.Store.GetFullImage(1).Image!;
        Assert.Equal((100, 50), (thumbnail.Width, thumbnail.Height)); // unprocessed would be 100x75
        Assert.Equal((120, 60), (full.Width, full.Height));           // unprocessed would be 400x300
    });

    [Fact]
    public void OnlyThumbnailRuns_AreMarkedAsPreviews() => SingleThreadedContext.Run(async () =>
    {
        var edges = new System.Collections.Concurrent.ConcurrentQueue<int?>();
        var probe = new Pipeline.RecordingProcessor("probe", image =>
        {
            edges.Enqueue(image.PreviewEdge);
            return image;
        });
        using var f = new Fixture(maxConcurrentThumbnails: 2, probe);
        await f.LoadFolderAsync(3);
        await f.AllThumbnailsSettledAsync();
        Assert.All(edges, edge => Assert.Equal(f.Loader.LastMinimumLongEdge, edge));

        edges.Clear();
        f.Viewport.ShowSingle(1);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);
        Assert.Equal([null, null, null], edges);
    });

    [Fact]
    public void ProcessorFailure_MarksSlotsFailed() => SingleThreadedContext.Run(async () =>
    {
        var failing = new Pipeline.RecordingProcessor("boom", image =>
            image.Metadata[ImageMetadataKeys.SourceFileName] == "image01.png" ? throw new InvalidOperationException("boom") : image);
        using var f = new Fixture(maxConcurrentThumbnails: 2, failing);
        await f.LoadFolderAsync(3);
        await f.AllThumbnailsSettledAsync();

        f.Viewport.ShowSingle(1);
        await SingleThreadedContext.WaitUntilAsync(() => f.Store.GetFullImage(1).State == ImageLoadState.Failed);

        Assert.Equal(ImageLoadState.Failed, f.Store.GetThumbnail(1).State);
        Assert.Equal("Could not load image.", f.Store.GetFullImage(1).Error);
        Assert.Equal(ImageLoadState.Ready, f.Store.GetThumbnail(0).State);
    });

    [Fact]
    public void FolderChange_CancelsTokenSeenByARunningProcessor() => SingleThreadedContext.Run(async () =>
    {
        var entered = new ManualResetEventSlim();
        bool? sawCancellation = null;
        var slow = new SlowProcessor(entered, cancelled => sawCancellation = cancelled);
        using var f = new Fixture(maxConcurrentThumbnails: 1, slow);
        await f.LoadFolderAsync(Fixture.References(1, "first"));
        await SingleThreadedContext.WaitUntilAsync(() => entered.IsSet);

        await f.LoadFolderAsync(Fixture.References(1, "second"));
        await SingleThreadedContext.WaitUntilAsync(() => sawCancellation is not null);

        Assert.True(sawCancellation);
    });

    // ---- Re-processing on settings change (Slice 5) ------------------------------------------------

    /// <summary>
    /// Configurable processor whose output width encodes the settings version (20 + version), small enough
    /// that thumbnails keep the same size — so every stored image reveals which settings produced it.
    /// </summary>
    private sealed class VersionedProcessor : IConfigurableImageProcessor
    {
        private volatile int _version;

        public string SettingsId => "test.versioned";

        public event EventHandler? SettingsChanged;

        public string GetSettingsJson() => $$"""{"version":{{_version}}}""";

        public bool TryApplySettingsJson(string json) => false;

        public void SetVersion(int version)
        {
            _version = version;
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        public ProcessedImage Process(ProcessedImage input, CancellationToken cancellationToken)
            => input with { Buffer = Pipeline.TestImages.Buffer(20 + _version, 10) };
    }

    private static List<FakeDisplayImage> HeldImages(Fixture f)
        => Enumerable.Range(0, f.Store.Images.Count)
            .SelectMany(i => new[] { f.Store.GetThumbnail(i).Image, f.Store.GetFullImage(i).Image })
            .OfType<FakeDisplayImage>()
            .ToList();

    [Fact]
    public void SettingsChange_RegeneratesEveryThumbnail_AndDisposesTheOldOnes() => SingleThreadedContext.Run(async () =>
    {
        var processor = new VersionedProcessor();
        using var f = new Fixture(maxConcurrentThumbnails: 2, processor);
        await f.LoadFolderAsync(4);
        await f.AllThumbnailsSettledAsync();
        var original = Enumerable.Range(0, 4).Select(i => f.Store.GetThumbnail(i).Image!).ToList();
        Assert.All(original, image => Assert.Equal(20, image.Width));

        processor.SetVersion(1);
        await SingleThreadedContext.WaitUntilAsync(() => Enumerable.Range(0, 4).All(i =>
            f.Store.GetThumbnail(i) is { State: ImageLoadState.Ready, Image.Width: 21 }));

        Assert.All(original, image => Assert.True(image.IsDisposed));
        Assert.All(Enumerable.Range(0, 4), i => Assert.Equal(2, f.Loader.Started(f[i])));
    });

    [Fact]
    public void SettingsChange_KeepsStaleThumbnailVisible_UntilItsReplacementIsReady() => SingleThreadedContext.Run(async () =>
    {
        var processor = new VersionedProcessor();
        using var f = new Fixture(maxConcurrentThumbnails: 1, processor);
        var images = Fixture.References(2);
        await f.LoadFolderAsync(images);
        await f.AllThumbnailsSettledAsync();
        var stale = f.Store.GetThumbnail(1).Image!;
        f.Loader.Close(images[1]);

        processor.SetVersion(1);
        await SingleThreadedContext.WaitUntilAsync(() => f.Loader.Started(images[1]) == 2);

        var refreshing = f.Store.GetThumbnail(1);
        Assert.Equal(ImageLoadState.Loading, refreshing.State);
        Assert.Same(stale, refreshing.Image);
        Assert.False(stale.IsDisposed);

        f.Loader.Open(images[1]);
        await SingleThreadedContext.WaitUntilAsync(() => f.Store.GetThumbnail(1).State == ImageLoadState.Ready);
        Assert.Equal(21, f.Store.GetThumbnail(1).Image!.Width);
        Assert.True(stale.IsDisposed);
    });

    [Fact]
    public void SettingsChange_InSingleMode_ReloadsWindow_KeepingCurrentImageVisible() => SingleThreadedContext.Run(async () =>
    {
        var processor = new VersionedProcessor();
        using var f = new Fixture(maxConcurrentThumbnails: 2, processor);
        var images = Fixture.References(4);
        await f.LoadFolderAsync(images);
        await f.AllThumbnailsSettledAsync();
        f.Viewport.ShowSingle(1);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);
        var displayed = f.Store.GetFullImage(1).Image!;
        f.Loader.Close(images[1]);

        processor.SetVersion(1);

        var reloading = f.Store.GetFullImage(1);
        Assert.Equal(ImageLoadState.Loading, reloading.State);
        Assert.Same(displayed, reloading.Image);

        await SingleThreadedContext.WaitUntilAsync(() => f.Store.GetFullImage(0).Image?.Width == 21 && f.Store.GetFullImage(2).Image?.Width == 21);
        Assert.False(displayed.IsDisposed);

        f.Loader.Open(images[1]);
        await SingleThreadedContext.WaitUntilAsync(() => f.Store.GetFullImage(1) is { State: ImageLoadState.Ready, Image.Width: 21 });
        Assert.True(displayed.IsDisposed);

        // Old thumbnails stay ready until they are replaced, so wait for the new ones themselves.
        await SingleThreadedContext.WaitUntilAsync(() => Enumerable.Range(0, 4).All(i => f.Store.GetThumbnail(i).Image?.Width == 21));
    });

    [Fact]
    public void RapidSettingsChanges_EndOnLatestSettings_AndLeakNothing() => SingleThreadedContext.Run(async () =>
    {
        var processor = new VersionedProcessor();
        using var f = new Fixture(maxConcurrentThumbnails: 2, processor);
        await f.LoadFolderAsync(6);
        await f.AllThumbnailsSettledAsync();
        f.Viewport.ShowSingle(3);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);

        processor.SetVersion(1);
        await Task.Delay(1);
        processor.SetVersion(2);
        processor.SetVersion(3);

        await SingleThreadedContext.WaitUntilAsync(() =>
            Enumerable.Range(0, 6).All(i => f.Store.GetThumbnail(i) is { State: ImageLoadState.Ready, Image.Width: 23 })
            && new[] { 2, 3, 4 }.All(i => f.Store.GetFullImage(i) is { State: ImageLoadState.Ready, Image.Width: 23 }));
        await Task.Delay(100); // let any superseded decodes finish and be discarded

        var held = HeldImages(f);
        Assert.Equal(9, held.Count);
        Assert.All(held, image => Assert.False(image.IsDisposed));
        Assert.All(f.Factory.Created.Except(held), image => Assert.True(image.IsDisposed));
    });

    [Fact]
    public void SettingsChange_WithoutImages_DoesNothing() => SingleThreadedContext.Run(async () =>
    {
        var processor = new VersionedProcessor();
        using var f = new Fixture(maxConcurrentThumbnails: 2, processor);

        processor.SetVersion(1);
        await Task.Delay(20);

        Assert.Equal(0, f.Loader.TotalStarted);
    });

    private sealed class SlowProcessor(ManualResetEventSlim entered, Action<bool> finished) : IImageProcessor
    {
        public ProcessedImage Process(ProcessedImage input, CancellationToken cancellationToken)
        {
            if (input.Metadata[ImageMetadataKeys.SourcePath].StartsWith(TestPaths.Folder("first"), StringComparison.Ordinal))
            {
                entered.Set();
                finished(cancellationToken.WaitHandle.WaitOne(TimeSpan.FromSeconds(5)));
            }

            return input;
        }
    }

    [Fact]
    public void Dispose_DisposesEveryHeldImage() => SingleThreadedContext.Run(async () =>
    {
        var f = new Fixture();
        await f.LoadFolderAsync(3);
        await f.AllThumbnailsSettledAsync();
        f.Viewport.ShowSingle(1);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);

        f.Dispose();

        Assert.Equal(6, f.Factory.Created.Count);
        Assert.All(f.Factory.Created, image => Assert.True(image.IsDisposed));
    });

    // ---- Large folders: visible first, memory cap, reduced decode (Slice 16, decision 30) -------------

    /// <summary>A 400x300 decode makes a 100x75 thumbnail: 100 × 4 × 75 bytes.</summary>
    private const long ThumbnailBytes = 100 * 4 * 75;

    private static ImageStoreOptions Capped(int thumbnails, int workers = 1)
        => new() { ThumbnailMaxEdge = ThumbnailEdge, MaxConcurrentThumbnailLoads = workers, ThumbnailCacheBytes = thumbnails * ThumbnailBytes };

    private static int[] Indices(Fixture f, ImageLoadState state)
        => Enumerable.Range(0, f.Store.Images.Count).Where(i => f.Store.GetThumbnail(i).State == state).ToArray();

    /// <summary>Waits until no thumbnail is loading and the loader has been quiet for a moment.</summary>
    private static async Task IdleAsync(Fixture f)
    {
        int before;
        do
        {
            before = f.Loader.TotalStarted;
            await SingleThreadedContext.WaitUntilAsync(() => Indices(f, ImageLoadState.Loading).Length == 0);
            await Task.Delay(50);
        }
        while (f.Loader.TotalStarted != before || Indices(f, ImageLoadState.Loading).Length != 0);
    }

    [Fact]
    public void VisibleThumbnails_AreMadeFirst_ThenNearbyOnes_ThenNearestFirstOutwards() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(maxConcurrentThumbnails: 1);
        var images = Fixture.References(30);
        f.Loader.Close(images[0]); // the only worker starts on the current image and waits there
        await f.LoadFolderAsync(images);
        await SingleThreadedContext.WaitUntilAsync(() => f.Loader.Started(images[0]) == 1);

        f.Store.SetVisibleRange(10, 12);
        f.Loader.Open(images[0]);
        await f.AllThumbnailsSettledAsync();

        var order = f.Loader.Order.Skip(1).Take(12).Select(n => int.Parse(n[5..7], System.Globalization.CultureInfo.InvariantCulture));
        // Visible 10–12; nearby is one screen (3) either side, ahead first; then outwards from the range.
        Assert.Equal([10, 11, 12, 13, 9, 14, 8, 15, 7, 16, 6, 17], order);
    });

    [Fact]
    public void BackgroundFilling_StopsAtTheMemoryCap() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(Capped(thumbnails: 5));
        await f.LoadFolderAsync(20);
        await IdleAsync(f);

        Assert.Equal([0, 1, 2, 3, 4], Indices(f, ImageLoadState.Ready)); // nearest the current image (0)
        Assert.Equal(5 * ThumbnailBytes, f.Store.ThumbnailBytesHeld);
        Assert.Equal(5, f.Loader.TotalStarted);
    });

    [Fact]
    public void ScrollingAway_DropsTheFarthestThumbnails_AndScrollingBack_MakesThemAgain() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(Capped(thumbnails: 5));
        await f.LoadFolderAsync(20);
        await IdleAsync(f);
        var early = Enumerable.Range(0, 5).Select(i => f.Store.GetThumbnail(i).Image!).ToList();

        f.Store.SetVisibleRange(15, 15);
        await IdleAsync(f);

        // Visible 15, nearby 14 and 16, then the two nearest that still fit.
        Assert.Equal([13, 14, 15, 16, 17], Indices(f, ImageLoadState.Ready));
        Assert.All(early, image => Assert.True(image.IsDisposed));
        Assert.True(f.Store.ThumbnailBytesHeld <= 5 * ThumbnailBytes);

        f.Store.SetVisibleRange(0, 0);
        await IdleAsync(f);

        Assert.Equal([0, 1, 2, 3, 4], Indices(f, ImageLoadState.Ready));
        Assert.Equal(2, f.Loader.Started(f[0])); // made, dropped, made again
    });

    [Fact]
    public void VisibleAndNearbyThumbnails_AreKept_EvenPastTheCap() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(Capped(thumbnails: 1));
        var images = Fixture.References(20);
        f.Loader.Close(images[0]);
        await f.LoadFolderAsync(images);
        await SingleThreadedContext.WaitUntilAsync(() => f.Loader.Started(images[0]) == 1);

        f.Store.SetVisibleRange(6, 7); // nearby: 4–5 and 8–9
        f.Loader.Open(images[0]);
        await IdleAsync(f);

        Assert.Equal([4, 5, 6, 7, 8, 9], Indices(f, ImageLoadState.Ready));
        Assert.Equal(6 * ThumbnailBytes, f.Store.ThumbnailBytesHeld); // image 0 was dropped for them
    });

    [Fact]
    public void SettingsChange_RemakesHeldThumbnails_VisibleFirst_AndAddsNoneBeyondTheCap() => SingleThreadedContext.Run(async () =>
    {
        var processor = new VersionedProcessor();
        // This processor makes 20x10 images (21x10 after the change), so a thumbnail is 800–840 bytes:
        // the cap holds five of the larger ones and no sixth of the smaller.
        using var f = new Fixture(Capped(thumbnails: 1) with { ThumbnailCacheBytes = 5 * 21 * 4 * 10 }, processor);
        await f.LoadFolderAsync(20);
        f.Store.SetVisibleRange(10, 10);
        await IdleAsync(f);
        var held = Indices(f, ImageLoadState.Ready);
        Assert.Equal([8, 9, 10, 11, 12], held);
        while (f.Loader.Order.TryDequeue(out _))
        {
        }

        processor.SetVersion(1);
        await SingleThreadedContext.WaitUntilAsync(() => held.All(i => f.Store.GetThumbnail(i) is { State: ImageLoadState.Ready, Image.Width: 21 }));
        await IdleAsync(f);

        Assert.Equal("image10.png", f.Loader.Order.First());
        Assert.Equal(held, Indices(f, ImageLoadState.Ready));
        Assert.Equal(held.Select(i => f[i].FileName).Order(), f.Loader.Order.Order()); // since the change: only the held ones
    });

    [Fact]
    public void Thumbnails_UseTheReducedDecode_AndFullSizeImagesDoNot() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture();
        await f.LoadFolderAsync(3);
        await f.AllThumbnailsSettledAsync();

        Assert.All(Enumerable.Range(0, 3), i => Assert.Equal(1, f.Loader.ReducedStarted(f[i])));
        Assert.Equal(ThumbnailEdge, f.Loader.LastMinimumLongEdge);

        f.Viewport.ShowSingle(1);
        await SingleThreadedContext.WaitUntilAsync(() => f.FullIndices(ImageLoadState.Ready).Length == 3);

        Assert.All(Enumerable.Range(0, 3), i => Assert.Equal(1, f.Loader.ReducedStarted(f[i])));
        Assert.All(Enumerable.Range(0, 3), i => Assert.Equal(2, f.Loader.Started(f[i])));
    });

    [Fact]
    public void ANewFolder_ForgetsTheVisibleRange() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(maxConcurrentThumbnails: 1);
        await f.LoadFolderAsync(Fixture.References(20, "first"));
        f.Store.SetVisibleRange(15, 16);
        await f.AllThumbnailsSettledAsync();
        while (f.Loader.Order.TryDequeue(out _))
        {
        }

        await f.LoadFolderAsync(Fixture.References(20, "second"));
        await f.AllThumbnailsSettledAsync();

        Assert.Equal("image00.png", f.Loader.Order.First()); // the current image, not old index 15
    });

    /// <summary>
    /// Pixel arrays are large-object-heap sized, and churning through them set off a full collection every
    /// few thumbnails. Store jobs take their pixels from native memory and free it when done (decision 30g).
    /// </summary>
    [Fact]
    public void StoreJobs_TakePixelsFromAScope_AndFreeThemWhenDone() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture();
        await f.LoadFolderAsync(6);
        f.Viewport.ShowSingle(2); // full-size loads too
        await f.AllThumbnailsSettledAsync();
        await SingleThreadedContext.WaitUntilAsync(() => f.Store.GetFullImage(2).State == ImageLoadState.Ready);
        await Task.Delay(50); // let the job that made the last image finish

        Assert.True(f.Loader.Buffers.Count >= 7); // six thumbnails and at least one full-size image
        Assert.All(f.Loader.Buffers, b =>
        {
            Assert.True(b.InScope);
            Assert.Throws<ObjectDisposedException>(() => b.Pixels.Span.Length);
        });
        Assert.False(PixelMemory.InScope); // nothing left behind on this thread
    });
}
