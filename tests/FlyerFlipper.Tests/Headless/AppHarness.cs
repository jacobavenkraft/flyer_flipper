using System.Collections.Concurrent;
using Avalonia.Threading;
using FlyerFlipper.Core.Appearance;
using FlyerFlipper.Core.Application;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Source;
using Avalonia.Media.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Presets;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Store;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.Imaging;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.UI.DependencyInjection;
using FlyerFlipper.UI.Imaging;
using FlyerFlipper.UI.Processors;
using FlyerFlipper.UI.ViewModels;
using FlyerFlipper.UI.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Headless;

/// <summary>
/// Composes the real services and view models (as <c>Program.cs</c> does) over a fake image source
/// and loader, so headless tests exercise the actual bindings and wiring.
/// </summary>
internal sealed class AppHarness : IDisposable
{
    public static readonly string Folder = TestPaths.Folder("flyers");

    private readonly Mock<IImageSource> _source = new();
    private readonly ServiceProvider _controls;
    private IReadOnlyList<ImageReference> _images = [];

    /// <param name="presetStore">Where presets are kept; in memory unless a test needs real files.</param>
    public AppHarness(IPresetStore? presetStore = null)
    {
        _source.Setup(s => s.Enumerate(It.IsAny<ImageSourceQuery>(), It.IsAny<CancellationToken>()))
            // Like the real source: a blank format wildcard (no formats checked) selects nothing.
            .Returns((ImageSourceQuery q, CancellationToken _) => q.FormatWildcard.Length == 0 ? [] : _images);

        Catalog = new ImageCatalog(_source.Object);
        Layout = new LayoutModeService();
        Viewport = new ViewportModeService(Catalog);
        Steps = new PipelineSteps(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);
        Pipeline = new ImageProcessingPipeline(Steps, []);
        _controls = new ServiceCollection()
            .AddSingleton<IPaletteDetector, PaletteDetector>()
            .AddSingleton<IPaletteAverager, PaletteAverager>()
            .AddSingleton<IViewportModeService>(Viewport)
            .AddSingleton<IImageCatalog>(Catalog)
            .AddSingleton<IImageLoader>(Loader)
            .AddSingleton(Steps)
            .AddSingleton<IImagePaletteReaders, ImagePaletteReaders>()
            .AddSingleton<ICurrentImagePalette, CurrentImagePalette>()
            .AddSingleton<IFolderPalette, FolderPalette>()
            .AddBuiltInProcessorControls()
            .BuildServiceProvider();
        Store = new ImageStore<Bitmap>(Catalog, Viewport, Loader, Pipeline, new SkiaThumbnailService(), new AvaloniaBitmapFactory());
        ImageSource = new ImageSourceViewModel(Catalog, FolderPicker);
        Grid = new ThumbnailGridViewModel(Store, Layout, Viewport);
        Single = new SingleImageViewModel(Viewport, Store);
        PipelineList = new PipelineListViewModel(Steps, _controls.GetServices<IProcessorControlProvider>(), Layout);
        Writer = new ProcessedImageWriter(Loader, Pipeline, new SkiaImageEncoder());
        SaveImage = new SaveImageViewModel(Viewport, Writer, SaveFilePicker, Choices, Export, Time);
        PresetStore = presetStore ?? new InMemoryPresetStore();
        Presets = new PipelinePresets(Steps, PresetStore);
        PresetsViewModel = new PresetsViewModel(Presets, PresetNameDialog, Choices, SaveImage);
        MainViewModel = new MainWindowViewModel(Layout, Viewport, Mock.Of<IApplicationShutdown>(), ImageSource, Grid, Single, PipelineList, SaveImage, PresetsViewModel, ExportDialog, PanelSizes, Theme);
    }

    public PipelineSteps Steps { get; }

    public IPresetStore PresetStore { get; }

    public PipelinePresets Presets { get; }

    public PresetsViewModel PresetsViewModel { get; }

    public StubPresetNameDialog PresetNameDialog { get; } = new();

    // The settings of the first step of each type. Looked up each time: loading settings replaces the steps.
    public ProcessorSettings<GrayscaleOptions> GrayscaleSettings => SettingsOf<GrayscaleOptions>(ProcessorTypeIds.Grayscale);

    public ProcessorSettings<ResizeOptions> ResizeSettings => SettingsOf<ResizeOptions>(ProcessorTypeIds.Resize);

    public ProcessorSettings<ChannelMapOptions> ChannelMapSettings => SettingsOf<ChannelMapOptions>(ProcessorTypeIds.ChannelMap);

    public ProcessorSettings<InvertOptions> InvertSettings => SettingsOf<InvertOptions>(ProcessorTypeIds.Invert);

    public ProcessorSettings<FlipOptions> FlipSettings => SettingsOf<FlipOptions>(ProcessorTypeIds.Flip);

    public ProcessorSettings<RotateOptions> RotateSettings => SettingsOf<RotateOptions>(ProcessorTypeIds.Rotate);

    public ProcessorSettings<WarpOptions> WarpSettings => SettingsOf<WarpOptions>(ProcessorTypeIds.Warp);

    /// <summary>Not in the default pipeline: add a step first.</summary>
    public ProcessorSettings<GrainOptions> GrainSettings => SettingsOf<GrainOptions>(ProcessorTypeIds.Grain);

    public ProcessorSettings<GlitchBandsOptions> GlitchBandsSettings => SettingsOf<GlitchBandsOptions>(ProcessorTypeIds.GlitchBands);

    public ProcessorSettings<BlockDisplacementOptions> BlockDisplacementSettings => SettingsOf<BlockDisplacementOptions>(ProcessorTypeIds.BlockDisplacement);

    public ProcessorSettings<PaletteRemapOptions> PaletteRemapSettings => SettingsOf<PaletteRemapOptions>(ProcessorTypeIds.PaletteRemap);

    /// <summary>The first step of the type; looked up each time, as loading settings replaces the steps.</summary>
    public PipelineStep StepOf(string typeId) => Steps.Steps.First(s => s.TypeId == typeId);

    public ImageProcessingPipeline Pipeline { get; }

    public PipelineListViewModel PipelineList { get; }

    public ImageCatalog Catalog { get; }

    public ControlsPanelSizes PanelSizes { get; } = new();

    public ThemePreference Theme { get; } = new();

    public LayoutModeService Layout { get; }

    public ViewportModeService Viewport { get; }

    public ImageStore<Bitmap> Store { get; }

    public FakeImageLoader Loader { get; } = new();

    /// <summary>Returns whatever <see cref="NextPickedFolder"/> holds; null means the user cancelled.</summary>
    public StubFolderPicker FolderPicker { get; } = new();

    /// <summary>Returns whatever <see cref="StubSaveFilePicker.NextPath"/> holds; null means the user cancelled.</summary>
    public StubSaveFilePicker SaveFilePicker { get; } = new();

    public StubChoiceDialog Choices { get; } = new();

    public StubExportDialog ExportDialog { get; } = new();

    public ExportPreferences Export { get; } = new();

    public FakeTimeProvider Time { get; } = new();

    public ProcessedImageWriter Writer { get; }

    public SaveImageViewModel SaveImage { get; }

    public ImageSourceViewModel ImageSource { get; }

    public ThumbnailGridViewModel Grid { get; }

    public SingleImageViewModel Single { get; }

    public MainWindowViewModel MainViewModel { get; }

    public MainWindow? Window { get; private set; }

    public MainWindow ShowWindow()
    {
        Window = new MainWindow(MainViewModel);
        Window.Show();
        Dispatcher.UIThread.RunJobs();
        return Window;
    }

    /// <summary>Sets what the fake source returns for any folder, without loading it.</summary>
    public void SetImages(int imageCount)
        => _images = Enumerable.Range(0, imageCount)
            .Select(i => new ImageReference(Path.Combine(Folder, $"image{i:D2}.png")))
            .ToArray();

    /// <summary>Sets exactly the images the fake source returns, without loading them.</summary>
    public void SetImages(params ImageReference[] images) => _images = images;

    public async Task LoadFolderAsync(int imageCount)
    {
        SetImages(imageCount);
        ImageSource.FolderPath = Folder;
        await ImageSource.LoadFolderCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Pumps the dispatcher until <paramref name="condition"/> holds (background loads finish).</summary>
    public static async Task WaitUntilAsync(Func<bool> condition, int timeoutMs = 5000)
    {
        var deadline = Environment.TickCount64 + timeoutMs;
        while (!condition())
        {
            if (Environment.TickCount64 > deadline)
            {
                throw new TimeoutException("Condition not met in time.");
            }

            Dispatcher.UIThread.RunJobs();
            await Task.Delay(10);
        }
    }

    public void Dispose()
    {
        Window?.Close();
        MainViewModel.Dispose();
        PresetsViewModel.Dispose();
        Presets.Dispose();
        SaveImage.Dispose();
        Single.Dispose();
        Grid.Dispose();
        Store.Dispose();
        Viewport.Dispose();
        PipelineList.Dispose();
        Pipeline.Dispose();
        Steps.Dispose();
        _controls.Dispose();
    }

    private ProcessorSettings<T> SettingsOf<T>(string typeId)
        where T : class
        => (ProcessorSettings<T>)Steps.Steps.First(s => s.TypeId == typeId).Instance!.Settings;
}

/// <summary>Returns a small solid image per path and records how often each path was decoded.</summary>
internal sealed class FakeImageLoader : IImageLoader
{
    private readonly ConcurrentDictionary<string, int> _loads = new(StringComparer.OrdinalIgnoreCase);

    public ConcurrentDictionary<string, bool> Failing { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Images to return instead of the generated ones.</summary>
    public ConcurrentDictionary<string, ImageBuffer> Images { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>When set, loading waits for it (or for cancellation).</summary>
    public ManualResetEventSlim? Gate { get; set; }

    public int LoadCount(ImageReference reference) => _loads.GetValueOrDefault(reference.FullPath);

    public int TotalLoads => _loads.Values.Sum();

    public SourceImage LoadAtLeast(ImageReference reference, int minimumLongEdge, CancellationToken cancellationToken = default)
        => Load(reference, cancellationToken);

    public SourceImage Load(ImageReference reference, CancellationToken cancellationToken = default)
    {
        _loads.AddOrUpdate(reference.FullPath, 1, static (_, n) => n + 1);
        cancellationToken.ThrowIfCancellationRequested();
        Gate?.Wait(cancellationToken);

        if (Failing.ContainsKey(reference.FullPath))
        {
            throw new ImageLoadException($"Corrupt image '{reference.FileName}'.");
        }

        if (Images.TryGetValue(reference.FullPath, out var image))
        {
            return new SourceImage(reference, image);
        }

        // Portrait "flyer" with colored horizontal bands (varying per file), so processing is visible in screenshots.
        const int width = 60;
        const int height = 80;
        var seed = (uint)StringComparer.OrdinalIgnoreCase.GetHashCode(reference.FullPath);
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            var band = (uint)(y / 20) + seed;
            byte r = (byte)(band * 97), g = (byte)(band * 57), b = (byte)(band * 23);
            for (var x = 0; x < width; x++)
            {
                var i = ((y * width) + x) * 4;
                pixels[i] = b;
                pixels[i + 1] = g;
                pixels[i + 2] = r;
                pixels[i + 3] = 0xFF;
            }
        }

        return new SourceImage(reference, new ImageBuffer(pixels, width, height, width * 4, ImagePixelFormat.Bgra8888Premultiplied));
    }
}
