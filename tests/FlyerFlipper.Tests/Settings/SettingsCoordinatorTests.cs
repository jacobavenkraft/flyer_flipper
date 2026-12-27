using System.Text.Json;
using Avalonia.Controls;
using FlyerFlipper.Core.Appearance;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Presets;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Settings;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Core.Store;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;
using FlyerFlipper.UI.Processors;
using FlyerFlipper.UI.Settings;
using FlyerFlipper.UI.ViewModels;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace FlyerFlipper.Tests.Settings;

public class SettingsCoordinatorTests
{
    private sealed class InMemorySettingsStore(AppSettings initial) : ISettingsStore
    {
        public AppSettings Stored { get; private set; } = initial;

        public List<AppSettings> Saves { get; } = [];

        public AppSettings Load() => Stored;

        public void Save(AppSettings settings)
        {
            Saves.Add(settings);
            Stored = settings;
        }
    }

    private sealed class FakeWindowPlacement : IWindowPlacementSource
    {
        public WindowPlacement? Current { get; private set; }

        public event EventHandler? Changed;

        public void MoveTo(WindowPlacement placement)
        {
            Current = placement;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class TypeOnlyProvider(string typeId) : IProcessorControlProvider
    {
        public string TypeId => typeId;

        public Control CreateControl(IProcessorSettings settings) => throw new NotSupportedException("Not needed without a window.");
    }

    private sealed class Fixture : IDisposable
    {
        private readonly Mock<IImageSource> _source = new();
        private readonly Dictionary<string, ImageReference[]> _folders = new(StringComparer.OrdinalIgnoreCase);

        public Fixture(AppSettings saved)
        {
            _source.Setup(s => s.Enumerate(It.IsAny<ImageSourceQuery>(), It.IsAny<CancellationToken>()))
                .Returns((ImageSourceQuery q, CancellationToken _) =>
                {
                    LastQuery = q;
                    return _folders.TryGetValue(q.RootPath, out var images)
                        ? images
                        : throw new DirectoryNotFoundException($"Folder not found: {q.RootPath}");
                });

            Store = new InMemorySettingsStore(saved);
            Catalog = new ImageCatalog(_source.Object);
            Viewport = new ViewportModeService(Catalog);
            ImageSource = new ImageSourceViewModel(Catalog, new StubFolderPicker());
            Steps = new PipelineSteps(BuiltInProcessorTypes.Create().Where(t => t.TypeId is ProcessorTypeIds.Grayscale or ProcessorTypeIds.Resize));
            PipelineList = new PipelineListViewModel(Steps, [new TypeOnlyProvider(ProcessorTypeIds.Grayscale), new TypeOnlyProvider(ProcessorTypeIds.Resize)], Layout);
            Presets = new PipelinePresets(Steps, PresetStore);
            Coordinator = new SettingsCoordinator(
                Store, Catalog, Layout, Viewport, Steps, Presets, ImageSource, PipelineList, Window, Export, PanelSizes, Theme, Time);
        }

        /// <summary>The query of the most recent load.</summary>
        public ImageSourceQuery? LastQuery { get; private set; }

        public InMemorySettingsStore Store { get; }

        public ImageCatalog Catalog { get; }

        public LayoutModeService Layout { get; } = new();

        public ControlsPanelSizes PanelSizes { get; } = new();

        public ThemePreference Theme { get; } = new();

        public ExportPreferences Export { get; } = new();

        public ViewportModeService Viewport { get; }

        public PipelineSteps Steps { get; }

        public InMemoryPresetStore PresetStore { get; } = new();

        public PipelinePresets Presets { get; }

        /// <summary>The settings of the first step of each type; looked up each time, as loading replaces the steps.</summary>
        public ProcessorSettings<GrayscaleOptions> GrayscaleSettings => SettingsOf<GrayscaleOptions>(ProcessorTypeIds.Grayscale);

        public ProcessorSettings<ResizeOptions> ResizeSettings => SettingsOf<ResizeOptions>(ProcessorTypeIds.Resize);

        /// <summary>The first step of the type; looked up each time, as loading replaces the steps.</summary>
        public PipelineStep StepOf(string typeId) => Steps.Steps.First(s => s.TypeId == typeId);

        private ProcessorSettings<T> SettingsOf<T>(string typeId)
            where T : class
            => (ProcessorSettings<T>)Steps.Steps.First(s => s.TypeId == typeId).Instance!.Settings;

        public ImageSourceViewModel ImageSource { get; }

        public PipelineListViewModel PipelineList { get; }

        public FakeWindowPlacement Window { get; } = new();

        public FakeTimeProvider Time { get; } = new();

        public SettingsCoordinator Coordinator { get; }

        public void AddFolder(string path, params string[] fileNames)
            => _folders[path] = fileNames.Select(n => new ImageReference(Path.Combine(path, n), n)).ToArray();

        public async Task StartAsync()
        {
            Coordinator.LoadAndApplyStartupState();
            await Coordinator.RestoreImagesAsync();
        }

        /// <summary>Advances the fake clock past the save delay and lets the save continuation run.</summary>
        public async Task ElapseSaveDelayAsync()
        {
            Time.Advance(SettingsCoordinator.SaveDelay);
            await SingleThreadedContext.WaitUntilAsync(() => true);
            await Task.Delay(20);
        }

        public void Dispose()
        {
            Coordinator.Dispose();
            Presets.Dispose();
            PipelineList.Dispose();
            Steps.Dispose();
            Viewport.Dispose();
        }
    }

    private static JsonElement Json(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static PipelineStepSettings Step(AppSettings saved, string type) => saved.Pipeline!.Single(s => s.Type == type);

    // ---- Thumbnail tuning (hand-edited only, 2026-12-13) -----------------------------------------

    [Fact]
    public void TheThumbnailSection_IsKeptAsWritten_AndAddedWithTheDefaultWhenMissing() => SingleThreadedContext.Run(async () =>
    {
        using (var edited = new Fixture(new AppSettings { Thumbnails = new ThumbnailSettings { CacheMegabytes = 32 } }))
        {
            await edited.StartAsync();
            edited.Layout.Toggle();
            await edited.ElapseSaveDelayAsync();
            Assert.Equal(32, edited.Store.Stored.Thumbnails?.CacheMegabytes);
        }

        using var plain = new Fixture(new AppSettings());
        await plain.StartAsync();
        plain.Layout.Toggle();
        await plain.ElapseSaveDelayAsync();
        Assert.Equal(ImageStoreOptions.DefaultCacheMegabytes, plain.Store.Stored.Thumbnails?.CacheMegabytes);
    });

    [Fact]
    public void TheExportParallelCount_IsKeptAsWritten_AndAddedWithTheDefaultWhenMissing() => SingleThreadedContext.Run(async () =>
    {
        using (var edited = new Fixture(new AppSettings { Export = new ExportSettings { MaxParallelImages = 3 } }))
        {
            await edited.StartAsync();
            edited.Layout.Toggle();
            await edited.ElapseSaveDelayAsync();
            Assert.Equal(3, edited.Store.Stored.Export?.MaxParallelImages);
        }

        foreach (var missing in new AppSettings[] { new(), new() { Export = new ExportSettings { MaxParallelImages = 0 } } })
        {
            using var plain = new Fixture(missing);
            await plain.StartAsync();
            plain.Layout.Toggle();
            await plain.ElapseSaveDelayAsync();
            Assert.Equal(ExportParallelism.Default, plain.Store.Stored.Export?.MaxParallelImages);
        }
    });

    // ---- Controls panel size (Slice 21) -----------------------------------------------------------

    [Fact]
    public void ThePanelSizes_AreRestored_AndSavedRounded_WhenDragged() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings { ControlsPanel = new ControlsPanelSettings { Vertical = 420, Horizontal = 360 } });
        await f.StartAsync();

        Assert.Equal((420d, 360d), (f.PanelSizes.Vertical, f.PanelSizes.Horizontal));

        f.PanelSizes.Set(LayoutOrientation.Vertical, 455.6); // a drag lands on fractions
        await f.ElapseSaveDelayAsync();

        Assert.Equal(new ControlsPanelSettings { Vertical = 456, Horizontal = 360 }, Assert.Single(f.Store.Saves).ControlsPanel);
    });

    [Fact]
    public void ThePanelSection_IsLeftOut_WhileBothAreAtTheirMinimum() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings { ControlsPanel = new ControlsPanelSettings { Vertical = 420 } });
        await f.StartAsync();

        f.PanelSizes.Set(LayoutOrientation.Vertical, double.NaN); // dragged back to the minimum
        await f.ElapseSaveDelayAsync();

        Assert.Null(Assert.Single(f.Store.Saves).ControlsPanel);
    });

    [Fact]
    public void ADamagedPanelSize_InTheFile_MeansTheMinimum() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings { ControlsPanel = new ControlsPanelSettings { Vertical = -40, Horizontal = 1e9 } });
        await f.StartAsync();

        Assert.True(double.IsNaN(f.PanelSizes.Vertical));
        Assert.True(double.IsNaN(f.PanelSizes.Horizontal));
        Assert.Null(f.Coordinator.Capture().ControlsPanel);
    });

    // ---- Theme (Slice 22) ------------------------------------------------------------------------

    [Fact]
    public void TheTheme_IsRestored_AndSavedWhenChosen() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings { Theme = AppTheme.Light });
        await f.StartAsync();

        Assert.Equal(AppTheme.Light, f.Theme.Theme);

        f.Theme.Set(AppTheme.Dark);
        await f.ElapseSaveDelayAsync();

        Assert.Equal(AppTheme.Dark, Assert.Single(f.Store.Saves).Theme);
    });

    [Fact]
    public void ADamagedTheme_InTheFile_MeansSystem() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings { Theme = (AppTheme)42 });
        await f.StartAsync();

        Assert.Equal(AppTheme.System, f.Theme.Theme);
        Assert.Equal(AppTheme.System, f.Coordinator.Capture().Theme);
    });

    // ---- Presets (decision 32i, Slice 18e) --------------------------------------------------------

    [Fact]
    public void TheCurrentPreset_IsRestoredAgainstItsFile_AndSavedWhenItChanges() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings { Preset = "Base" });
        f.PresetStore.Presets["Base"] = [new PipelineStepSettings(Guid.NewGuid(), ProcessorTypeIds.Resize, true, default)];
        await f.StartAsync();

        Assert.Equal("Base", f.Presets.CurrentName);
        Assert.True(f.Presets.IsModified); // the restored steps are the defaults, not the preset's
        Assert.Equal("Base", f.Coordinator.Capture().Preset);

        f.Presets.Load("Base");
        await f.ElapseSaveDelayAsync();
        Assert.Equal("Base", f.Store.Stored.Preset);
        Assert.Equal([ProcessorTypeIds.Resize], f.Store.Stored.Pipeline!.Select(s => s.Type));

        f.Presets.Delete("Base");
        await f.ElapseSaveDelayAsync();
        Assert.Null(f.Store.Stored.Preset);
    });

    // ---- Pipeline steps (decision 32, Slice 18a) --------------------------------------------------

    [Fact]
    public void AFreshStart_HasOneStepPerType_InDefaultOrder_AllOff() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings());
        await f.StartAsync();

        Assert.Equal([ProcessorTypeIds.Grayscale, ProcessorTypeIds.Resize], f.Steps.Steps.Select(s => s.TypeId));
        Assert.All(f.Steps.Steps, s => Assert.False(s.IsEnabled));
        Assert.Equal("Grayscale", f.PipelineList.SelectedName);
    });

    [Fact]
    public void AVersion1File_BecomesOneStepPerType_AndIsSavedAsVersion2() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings
        {
            Version = 1,
            ActiveProcessorTab = "Resize",
            Processors = new Dictionary<string, JsonElement>
            {
                ["flyerflipper.resize"] = Json("""{"enabled":true,"maxWidth":320,"maxHeight":240}"""),
            },
        });
        await f.StartAsync();

        f.Coordinator.Flush(); // nothing changed yet
        Assert.Empty(f.Store.Saves);
        f.Layout.Toggle();
        f.Coordinator.Flush();

        var saved = Assert.Single(f.Store.Saves);
        Assert.Equal(2, saved.Version);
        Assert.Null(saved.Processors);
        Assert.Null(saved.ActiveProcessorTab);
        Assert.Equal(f.Steps.Steps.Select(s => s.Id), saved.Pipeline!.Select(s => s.Id));
        Assert.Equal(f.Steps.Steps[1].Id, saved.ActiveStepId);
        Assert.Equal(320, Step(saved, ProcessorTypeIds.Resize).Options.GetProperty("maxWidth").GetInt32());
        Assert.Equal<bool?>([false, true], saved.Pipeline!.Select(s => s.Enabled)); // on/off moved out of the options
        Assert.False(Step(saved, ProcessorTypeIds.Resize).Options.TryGetProperty("enabled", out _));
    });

    [Fact]
    public void AVersion2File_RestoresTheSteps_TheirIdsOnOffAndOptions_AndTheSelectedStep() => SingleThreadedContext.Run(async () =>
    {
        var resizeId = Guid.NewGuid();
        var grayscaleId = Guid.NewGuid();
        using var f = new Fixture(new AppSettings
        {
            ActiveStepId = grayscaleId,
            Pipeline =
            [
                new(resizeId, ProcessorTypeIds.Resize, false, Json("""{"maxWidth":320,"maxHeight":240}""")),
                new(grayscaleId, ProcessorTypeIds.Grayscale, null, Json("""{"enabled":true}""")), // as Slice 18a wrote it
            ],
        });
        await f.StartAsync();

        Assert.Equal([resizeId, grayscaleId], f.Steps.Steps.Select(s => s.Id));
        Assert.Equal(new ResizeOptions(320, 240), f.ResizeSettings.Current);
        Assert.Equal([false, true], f.Steps.Steps.Select(s => s.IsEnabled));
        Assert.Equal(grayscaleId, f.PipelineList.SelectedStepId);
        Assert.Equal(1, f.PipelineList.SelectedIndex);
    });

    [Fact]
    public void AVersion2File_KeepsUnavailableStepsInPlace_AndGivesRepeatedIdsNewOnes() => SingleThreadedContext.Run(async () =>
    {
        var id = Guid.NewGuid();
        using var f = new Fixture(new AppSettings
        {
            Pipeline =
            [
                new(id, ProcessorTypeIds.Grayscale, true, Json("{}")),
                new(id, "someplugin.sepia", true, Json("""{"strength":0.4}""")),
                new(Guid.Empty, ProcessorTypeIds.Resize, null, Json("""{"maxWidth":-5}""")),
            ],
        });
        await f.StartAsync();
        f.Layout.Toggle();
        f.Coordinator.Flush();

        var saved = Assert.Single(f.Store.Saves).Pipeline!;
        Assert.Equal([ProcessorTypeIds.Grayscale, "someplugin.sepia", ProcessorTypeIds.Resize], saved.Select(s => s.Type));
        Assert.Equal(id, saved[0].Id);
        Assert.Equal(3, saved.Select(s => s.Id).Distinct().Count());
        Assert.DoesNotContain(Guid.Empty, saved.Select(s => s.Id));
        Assert.Equal(0.4, saved[1].Options.GetProperty("strength").GetDouble());
        Assert.True(saved[1].Enabled);
        Assert.Equal(new ResizeOptions(), f.ResizeSettings.Current); // invalid options keep the defaults
    });

    [Fact]
    public void Startup_AppliesLayoutScalingTabAndProcessorSnippets() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings
        {
            Orientation = LayoutOrientation.Horizontal,
            ScaleMode = ViewportScaleMode.StretchToFill,
            ActiveProcessorTab = "Resize",
            Processors = new Dictionary<string, JsonElement>
            {
                ["flyerflipper.grayscale"] = Json("""{"enabled":true}"""),
                ["flyerflipper.resize"] = Json("""{"enabled":true,"maxWidth":320,"maxHeight":240}"""),
            },
        });

        await f.StartAsync();

        Assert.Equal(LayoutOrientation.Horizontal, f.Layout.Orientation);
        Assert.Equal(ViewportScaleMode.StretchToFill, f.Viewport.ScaleMode);
        Assert.Equal("Resize", f.PipelineList.SelectedName);
        Assert.True(f.StepOf(ProcessorTypeIds.Grayscale).IsEnabled);
        Assert.True(f.StepOf(ProcessorTypeIds.Resize).IsEnabled);
        Assert.Equal(new ResizeOptions(320, 240), f.ResizeSettings.Current);
        Assert.Empty(f.Store.Saves); // restoring alone doesn't need a save
    });

    [Fact]
    public void Startup_InvalidProcessorSnippetOrUnknownTab_KeepsDefaults() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings
        {
            ActiveProcessorTab = "Sepia",
            Processors = new Dictionary<string, JsonElement> { ["flyerflipper.resize"] = Json("""{"maxWidth":-5}""") },
        });

        await f.StartAsync();

        Assert.Equal("Grayscale", f.PipelineList.SelectedName);
        Assert.Equal(new ResizeOptions(), f.ResizeSettings.Current);
    });

    [Fact]
    public void Restore_ReopensFolder_SelectsImageByFileName_AndReturnsToSingleView() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings
        {
            LastFolder = @"D:\flyers",
            ViewedImagePath = "Boise_ID.jpg",
            ViewportMode = ViewportMode.Single,
        });
        f.AddFolder(@"D:\flyers", "Atlanta_GA.jpg", "Austin_TX.jpg", "Boise_ID.jpg", "Denver_CO.jpg");

        await f.StartAsync();

        Assert.Equal(@"D:\flyers", f.ImageSource.FolderPath);
        Assert.Equal(4, f.Catalog.Images.Count);
        Assert.Equal("Boise_ID.jpg", f.Viewport.CurrentImage?.FileName);
        Assert.Equal(ViewportMode.Single, f.Viewport.Mode);
    });

    [Fact]
    public void Restore_ViewedFileGone_SelectsFirstImage() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings
        {
            LastFolder = @"D:\flyers",
            ViewedImagePath = "Deleted.jpg",
            ViewportMode = ViewportMode.Single,
        });
        f.AddFolder(@"D:\flyers", "Atlanta_GA.jpg", "Austin_TX.jpg");

        await f.StartAsync();

        Assert.Equal(0, f.Viewport.CurrentIndex);
        Assert.Equal(ViewportMode.Single, f.Viewport.Mode);
    });

    [Fact]
    public void Restore_MissingFolder_ShowsError_AndKeepsSavedFolderAndImage() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings
        {
            LastFolder = @"E:\unplugged",
            ViewedImageFileName = "Boise_ID.jpg",
            ViewportMode = ViewportMode.Single,
        });

        await f.StartAsync();
        f.Layout.Toggle(); // any change triggers a save
        await f.ElapseSaveDelayAsync();

        Assert.Equal(@"E:\unplugged", f.ImageSource.FolderPath);
        Assert.True(f.ImageSource.HasError);
        Assert.Contains("Folder not found", f.ImageSource.StatusMessage);
        Assert.Empty(f.Catalog.Images);

        var saved = Assert.Single(f.Store.Saves);
        Assert.Equal(@"E:\unplugged", saved.LastFolder);
        Assert.Equal("Boise_ID.jpg", saved.ViewedImagePath);
        Assert.Equal(ViewportMode.Single, saved.ViewportMode);
    });

    [Fact]
    public void Changes_AreSavedOnceAfterTheDebounceDelay() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings());
        f.AddFolder(@"D:\flyers", "a.jpg", "b.jpg", "c.jpg");
        await f.StartAsync();

        f.Layout.Toggle();
        f.Viewport.SetScaleMode(ViewportScaleMode.ActualSize);
        f.StepOf(ProcessorTypeIds.Grayscale).IsEnabled = true;
        f.Time.Advance(SettingsCoordinator.SaveDelay / 2);
        await Task.Delay(20);
        Assert.Empty(f.Store.Saves);

        f.PipelineList.SelectedIndex = 1; // restarts the countdown
        f.Time.Advance(SettingsCoordinator.SaveDelay / 2);
        await Task.Delay(20);
        Assert.Empty(f.Store.Saves);

        await f.ElapseSaveDelayAsync();
        var saved = Assert.Single(f.Store.Saves);
        Assert.Equal(LayoutOrientation.Horizontal, saved.Orientation);
        Assert.Equal(ViewportScaleMode.ActualSize, saved.ScaleMode);
        Assert.Equal(f.Steps.Steps[1].Id, saved.ActiveStepId);
        Assert.True(Step(saved, ProcessorTypeIds.Grayscale).Enabled);
    });

    [Fact]
    public void SavedState_CapturesFolderImageModeAndWindow() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings());
        f.AddFolder(@"D:\flyers", "a.jpg", "b.jpg", "c.jpg");
        await f.StartAsync();

        f.ImageSource.FolderPath = @"D:\flyers";
        await f.ImageSource.LoadFolderCommand.ExecuteAsync(null);
        f.Viewport.ShowSingle(2);
        f.Window.MoveTo(new WindowPlacement(40, 50, 1200, 800, IsMaximized: true));
        await f.ElapseSaveDelayAsync();

        var saved = f.Store.Saves.Last();
        Assert.Equal(@"D:\flyers", saved.LastFolder);
        Assert.Equal("c.jpg", saved.ViewedImagePath);
        Assert.Equal(ViewportMode.Single, saved.ViewportMode);
        Assert.Equal(new WindowPlacement(40, 50, 1200, 800, true), saved.Window);
    });

    [Fact]
    public void Flush_SavesPendingChangesImmediately_AndOnlyWhenDirty() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings());
        await f.StartAsync();

        f.Coordinator.Flush();
        Assert.Empty(f.Store.Saves);

        f.Layout.Toggle();
        f.Coordinator.Flush();
        Assert.Single(f.Store.Saves);

        await f.ElapseSaveDelayAsync(); // the cancelled debounce must not save again
        Assert.Single(f.Store.Saves);
    });

    [Fact]
    public void ProcessorEntriesForUnregisteredProcessors_ArePreserved() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings
        {
            Processors = new Dictionary<string, JsonElement>
            {
                ["someplugin.sepia"] = Json("""{"strength":0.4}"""),
                ["flyerflipper.grayscale"] = Json("""{"enabled":false}"""),
            },
        });
        await f.StartAsync();

        f.StepOf(ProcessorTypeIds.Grayscale).IsEnabled = true;
        await f.ElapseSaveDelayAsync();

        var saved = Assert.Single(f.Store.Saves);
        Assert.Equal([ProcessorTypeIds.Grayscale, ProcessorTypeIds.Resize, "someplugin.sepia"], saved.Pipeline!.Select(s => s.Type));
        Assert.Equal(0.4, Step(saved, "someplugin.sepia").Options.GetProperty("strength").GetDouble());
        Assert.True(Step(saved, ProcessorTypeIds.Grayscale).Enabled);
        Assert.False(f.PipelineList.SelectByName("someplugin.sepia")); // an unavailable step gets no row
    });

    [Fact]
    public void ChangesDuringRestore_AreSavedOnceRestoreCompletes() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings { LastFolder = @"D:\flyers" });
        f.AddFolder(@"D:\flyers", "a.jpg");
        f.Coordinator.LoadAndApplyStartupState();

        f.Window.MoveTo(new WindowPlacement(1, 2, 900, 600, false)); // window shown while restoring
        f.Time.Advance(SettingsCoordinator.SaveDelay * 2);
        await Task.Delay(20);
        Assert.Empty(f.Store.Saves);

        await f.Coordinator.RestoreImagesAsync();
        await f.ElapseSaveDelayAsync();

        var saved = Assert.Single(f.Store.Saves);
        Assert.Equal(new WindowPlacement(1, 2, 900, 600, false), saved.Window);
        Assert.Equal(@"D:\flyers", saved.LastFolder);
    });

    [Fact]
    public void ExportSettings_AreRestored_AndSavedWhenTheyChange() => SingleThreadedContext.Run(async () =>
    {
        var saved = new ExportSettings { OutputFolder = @"D:\out", Format = ImageFileFormat.Bmp, Quality = 60 };
        using var f = new Fixture(new AppSettings { Export = saved });
        await f.StartAsync();

        Assert.Equal(saved, f.Export.Current);

        f.Export.Current = saved with { Quality = 80 };
        await f.ElapseSaveDelayAsync();

        // The parallel count is written with the value in effect (decision 33a).
        Assert.Equal(saved with { Quality = 80, MaxParallelImages = ExportParallelism.Default }, Assert.Single(f.Store.Saves).Export);
    });

    // ---- Source options and the viewed image (decision 29g) ----------------------------------------

    [Fact]
    public void SourceSettings_AreRestoredBeforeTheFolderLoads() => SingleThreadedContext.Run(async () =>
    {
        var source = new SourceSettings(true, [ImageFileFormat.Png], "IMG_*");
        using var f = new Fixture(new AppSettings { LastFolder = @"D:\flyers", Source = source });
        f.AddFolder(@"D:\flyers", "a.png");

        await f.StartAsync();

        Assert.Equal(source, f.ImageSource.Settings);
        Assert.Equal(source.ToQuery(@"D:\flyers"), f.LastQuery);
    });

    [Fact]
    public void SourceSettings_AreSavedWhenTheyChange() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings());
        await f.StartAsync();

        f.ImageSource.NameWildcard = "PIC_*";
        await f.ImageSource.CommitOptionsCommand.ExecuteAsync(null);
        await f.ElapseSaveDelayAsync();

        Assert.Equal(new SourceSettings(NameWildcard: "PIC_*"), Assert.Single(f.Store.Saves).Source);
    });

    [Fact]
    public void AFileWithoutSourceSettings_UsesTheDefaults() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings { Source = null });
        await f.StartAsync();

        Assert.Equal(new SourceSettings(), f.ImageSource.Settings);
    });

    [Fact]
    public void ViewedImage_InASubfolder_IsSavedAndRestoredByRelativePath() => SingleThreadedContext.Run(async () =>
    {
        var nested = Path.Combine("2024", "same.jpg");
        using var f = new Fixture(new AppSettings
        {
            LastFolder = @"D:\flyers",
            Source = new SourceSettings(IncludeSubfolders: true),
            ViewedImagePath = nested,
        });
        f.AddFolder(@"D:\flyers", Path.Combine("2023", "same.jpg"), nested, "same.jpg");

        await f.StartAsync();
        Assert.Equal(1, f.Viewport.CurrentIndex);

        f.Viewport.Select(2);
        await f.ElapseSaveDelayAsync();
        Assert.Equal("same.jpg", Assert.Single(f.Store.Saves).ViewedImagePath);
    });

    [Fact]
    public void ViewedImage_FromAFileBeforeSlice15_IsFoundByFileName() => SingleThreadedContext.Run(async () =>
    {
        using var f = new Fixture(new AppSettings { LastFolder = @"D:\flyers", ViewedImageFileName = "b.jpg" });
        f.AddFolder(@"D:\flyers", "a.jpg", "b.jpg");

        await f.StartAsync();
        f.Layout.Toggle();
        await f.ElapseSaveDelayAsync();

        Assert.Equal(1, f.Viewport.CurrentIndex);
        var saved = Assert.Single(f.Store.Saves);
        Assert.Equal("b.jpg", saved.ViewedImagePath);
        Assert.Null(saved.ViewedImageFileName);
    });
}
