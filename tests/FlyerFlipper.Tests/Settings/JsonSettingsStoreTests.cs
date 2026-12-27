using System.Text.Json;
using FlyerFlipper.Core.Appearance;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Settings;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.Infrastructure.Settings;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Settings;

public class JsonSettingsStoreTests : IDisposable
{
    private readonly TempDirectory _temp = new();

    public void Dispose() => _temp.Dispose();

    private string SettingsPath => Path.Combine(_temp.Path, "nested", "FlyerFlipper", "settings.json");

    private static JsonElement Json(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static readonly Guid GrayscaleStep = Guid.Parse("8f0c2a51-5d0e-4a3e-9c64-0d2f7b1e4a10");

    private static readonly Guid ResizeStep = Guid.Parse("1b7e9d33-2c4f-4f6a-8e15-6a9c0b3d2e21");

    private static AppSettings FullySpecified() => new()
    {
        LastFolder = @"D:\flyers",
        Orientation = LayoutOrientation.Horizontal,
        ViewportMode = ViewportMode.Single,
        ViewedImagePath = "Austin_TX.jpg",
        ScaleMode = ViewportScaleMode.ActualSize,
        ActiveStepId = ResizeStep,
        Window = new WindowPlacement(-1200, 80, 1024.5, 700, IsMaximized: true),
        Pipeline =
        [
            new(GrayscaleStep, "flyerflipper.grayscale", true, Json("{}")),
            new(ResizeStep, "flyerflipper.resize", false, Json("""{"maxWidth":640,"maxHeight":480}""")),
        ],
    };

    [Fact]
    public void Load_WhenNothingSaved_ReturnsDefaults()
    {
        var store = new JsonSettingsStore(SettingsPath);

        var settings = store.Load();

        Assert.Equal(AppSettings.CurrentVersion, settings.Version);
        Assert.Null(settings.LastFolder);
        Assert.Equal(LayoutOrientation.Vertical, settings.Orientation);
        Assert.Null(settings.Pipeline);
        Assert.Null(settings.Processors);
        Assert.False(File.Exists(SettingsPath + JsonSettingsStore.BadFileSuffix));
    }

    [Fact]
    public void SaveThenLoad_RoundTripsEverything()
    {
        var store = new JsonSettingsStore(SettingsPath);
        var saved = FullySpecified();

        store.Save(saved);
        var loaded = new JsonSettingsStore(SettingsPath).Load();

        Assert.Equal(saved.LastFolder, loaded.LastFolder);
        Assert.Equal(saved.Orientation, loaded.Orientation);
        Assert.Equal(saved.ViewportMode, loaded.ViewportMode);
        Assert.Equal(saved.ViewedImagePath, loaded.ViewedImagePath);
        Assert.Equal(saved.ScaleMode, loaded.ScaleMode);
        Assert.Equal(ResizeStep, loaded.ActiveStepId);
        Assert.Equal(saved.Window, loaded.Window);
        Assert.Equal([GrayscaleStep, ResizeStep], loaded.Pipeline!.Select(s => s.Id));
        Assert.Equal(["flyerflipper.grayscale", "flyerflipper.resize"], loaded.Pipeline!.Select(s => s.Type));
        Assert.Equal<bool?>([true, false], loaded.Pipeline!.Select(s => s.Enabled));
        Assert.Equal(640, loaded.Pipeline![1].Options.GetProperty("maxWidth").GetInt32());
    }

    [Fact]
    public void Save_WritesReadableJson_WithNamedEnumsAndEmbeddedProcessorObjects()
    {
        new JsonSettingsStore(SettingsPath).Save(FullySpecified());

        var text = File.ReadAllText(SettingsPath);

        Assert.Contains("\"orientation\": \"Horizontal\"", text);
        Assert.Contains("\"scaleMode\": \"ActualSize\"", text);
        Assert.Contains("\"version\": 2", text);
        Assert.Contains("\"options\": {", text); // an object, not an escaped string
        Assert.DoesNotContain("\"processors\"", text); // the version 1 fields are no longer written
        Assert.DoesNotContain("\"activeProcessorTab\"", text);
        Assert.False(File.Exists(SettingsPath + ".tmp"));
    }

    [Fact]
    public void AThumbnailsSection_IsRead_AndOnlyLeftOutWhenNull()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{ "version": 2, "thumbnails": { "cacheMegabytes": 96 } }""");

        Assert.Equal(96, new JsonSettingsStore(SettingsPath).Load().Thumbnails?.CacheMegabytes);

        new JsonSettingsStore(SettingsPath).Save(new AppSettings());
        Assert.DoesNotContain("thumbnails", File.ReadAllText(SettingsPath));
    }

    [Fact]
    public void TheExportParallelCount_IsReadAndWritten_AsMaxParallelImages()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{ "version": 2, "export": { "quality": 70, "maxParallelImages": 5 } }""");

        var loaded = new JsonSettingsStore(SettingsPath).Load();
        Assert.Equal((5, 70), (loaded.Export?.MaxParallelImages, loaded.Export?.Quality));

        new JsonSettingsStore(SettingsPath).Save(loaded);
        Assert.Contains("\"maxParallelImages\": 5", File.ReadAllText(SettingsPath));
    }

    [Fact]
    public void TheControlsPanelSection_IsReadAndWritten_LeavingOutAMissingSize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{ "version": 2, "controlsPanel": { "vertical": 420 } }""");

        var loaded = new JsonSettingsStore(SettingsPath).Load();
        Assert.Equal(new ControlsPanelSettings { Vertical = 420 }, loaded.ControlsPanel);

        new JsonSettingsStore(SettingsPath).Save(loaded with { ControlsPanel = new ControlsPanelSettings { Horizontal = 360 } });
        var written = File.ReadAllText(SettingsPath);
        Assert.Contains("\"controlsPanel\"", written);
        Assert.Contains("\"horizontal\": 360", written);
        Assert.DoesNotContain("\"vertical\"", written);

        new JsonSettingsStore(SettingsPath).Save(new AppSettings());
        Assert.DoesNotContain("controlsPanel", File.ReadAllText(SettingsPath));
    }

    [Fact]
    public void TheTheme_IsWrittenByName_AndAFileWithoutOne_MeansSystem()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{ "version": 2 }""");
        Assert.Equal(AppTheme.System, new JsonSettingsStore(SettingsPath).Load().Theme);

        new JsonSettingsStore(SettingsPath).Save(new AppSettings { Theme = AppTheme.Dark });
        Assert.Contains("\"theme\": \"Dark\"", File.ReadAllText(SettingsPath));
        Assert.Equal(AppTheme.Dark, new JsonSettingsStore(SettingsPath).Load().Theme);
    }

    [Fact]
    public void Save_ReplacesPreviousFile()
    {
        var store = new JsonSettingsStore(SettingsPath);
        store.Save(FullySpecified());

        store.Save(new AppSettings { LastFolder = @"E:\other" });

        Assert.Equal(@"E:\other", store.Load().LastFolder);
    }

    [Theory]
    [InlineData("{ this is not json")]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("""{"orientation":"Diagonal"}""")]
    [InlineData("[1, 2, 3]")]
    public void Load_CorruptFile_ReturnsDefaults_AndSetsFileAside(string contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, contents);

        var settings = new JsonSettingsStore(SettingsPath).Load();

        Assert.Null(settings.LastFolder);
        Assert.False(File.Exists(SettingsPath));
        Assert.Equal(contents, File.ReadAllText(SettingsPath + JsonSettingsStore.BadFileSuffix));
    }

    [Fact]
    public void Load_CorruptFile_ReplacesAnOlderBadFile()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath + JsonSettingsStore.BadFileSuffix, "older");
        File.WriteAllText(SettingsPath, "newer garbage");

        new JsonSettingsStore(SettingsPath).Load();

        Assert.Equal("newer garbage", File.ReadAllText(SettingsPath + JsonSettingsStore.BadFileSuffix));
    }

    [Fact]
    public void Load_UnreadableFile_ReturnsDefaultsWithoutThrowing()
    {
        new JsonSettingsStore(SettingsPath).Save(FullySpecified());
        using var exclusiveLock = new FileStream(SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var settings = new JsonSettingsStore(SettingsPath).Load();

        Assert.Null(settings.LastFolder);
    }

    [Fact]
    public void Load_IgnoresUnknownProperties_AndMissingOnesKeepDefaults()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """
            {
              // written by a newer version
              "version": 2,
              "lastFolder": "D:\\flyers",
              "someFutureSetting": { "x": 1 },
            }
            """);

        var settings = new JsonSettingsStore(SettingsPath).Load();

        Assert.Equal(2, settings.Version);
        Assert.Equal(@"D:\flyers", settings.LastFolder);
        Assert.Equal(ViewportScaleMode.FitToWindow, settings.ScaleMode);
        Assert.Null(settings.Window);
    }

    [Fact]
    public void DefaultFilePath_IsPerUserFlyerFlipperSettingsJson()
    {
        var path = JsonSettingsStore.DefaultFilePath;

        Assert.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), path);
        Assert.EndsWith(Path.Combine("FlyerFlipper", "settings.json"), path);
    }

    [Fact]
    public void ExportSettings_RoundTrip_WithTheFormatByName()
    {
        var store = new JsonSettingsStore(SettingsPath);
        var export = new FlyerFlipper.Core.Export.ExportSettings
        {
            OutputFolder = @"D:\out",
            Format = FlyerFlipper.Core.Export.ImageFileFormat.Webp,
            Quality = 72,
            SaveFolder = @"E:\saved",
        };

        store.Save(new AppSettings { Export = export });

        Assert.Equal(export, store.Load().Export);
        Assert.Contains("\"format\": \"Webp\"", File.ReadAllText(SettingsPath));
    }

    [Fact]
    public void AnOlderFile_HasNoExportSettings()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{"version":1,"lastFolder":"D:\flyers"}""");

        Assert.Null(new JsonSettingsStore(SettingsPath).Load().Export); // the coordinator then uses the defaults
    }

    [Fact]
    public void APartialExportEntry_KeepsTheDefaultsForWhatIsMissing()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{"version":1,"export":{"format":"Png"}}""");

        Assert.Equal(
            new FlyerFlipper.Core.Export.ExportSettings { Format = FlyerFlipper.Core.Export.ImageFileFormat.Png },
            new JsonSettingsStore(SettingsPath).Load().Export);
    }

    // ---- Slice 15: source options and repairs (decision 29) ----------------------------------------

    [Fact]
    public void SourceSettings_RoundTrip_WithTheFormatsByName()
    {
        var store = new JsonSettingsStore(SettingsPath);
        var source = new SourceSettings(true, [ImageFileFormat.Jpeg, ImageFileFormat.Webp], "IMG_*");

        store.Save(new AppSettings { Source = source, ViewedImagePath = Path.Combine("2024", "a.png") });
        var loaded = store.Load();

        Assert.Equal(source, loaded.Source);
        Assert.Equal(Path.Combine("2024", "a.png"), loaded.ViewedImagePath);
        var json = File.ReadAllText(SettingsPath);
        Assert.Contains("\"Webp\"", json);
        Assert.DoesNotContain("viewedImageFileName", json); // only read, for older files
        Assert.DoesNotContain("selectedFormats", json);     // derived from formats, not saved
    }

    [Fact]
    public void SourceSettings_NoFormats_RoundTripAsEmpty_NotAsAll()
    {
        var store = new JsonSettingsStore(SettingsPath);

        store.Save(new AppSettings { Source = new SourceSettings(Formats: []) });

        Assert.Empty(store.Load().Source!.SelectedFormats);
    }

    [Fact]
    public void APartialSourceEntry_KeepsTheDefaultsForWhatIsMissing()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{"version":1,"source":{"includeSubfolders":true}}""");

        Assert.Equal(new SourceSettings(IncludeSubfolders: true), new JsonSettingsStore(SettingsPath).Load().Source);
    }

    [Fact]
    public void AnOlderFile_HasNoSourceSettings_AndKeepsItsViewedFileName()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """{"version":1,"viewedImageFileName":"a.png"}""");

        var settings = new JsonSettingsStore(SettingsPath).Load();

        Assert.Null(settings.Source);
        Assert.Equal("a.png", settings.ViewedImageFileName);
        Assert.Null(settings.ViewedImagePath);
    }

    [Theory]
    [InlineData("""{"lastFolder":"D:\\flyers"}""")]
    [InlineData("""{"version":0,"processors":null}""")]
    public void AFileMissingProcessorsOrVersion_IsRepaired(string contents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, contents);

        var settings = new JsonSettingsStore(SettingsPath).Load();

        Assert.Null(settings.Processors); // read as "no saved processor settings": the default pipeline
        Assert.Equal(AppSettings.CurrentVersion, settings.Version);
    }

    [Fact]
    public void AVersion1File_StillLoadsItsProcessorSettingsAndTab_ForTheMigration()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """
            {
              "version": 1,
              "activeProcessorTab": "Resize",
              "processors": {
                "flyerflipper.grayscale": { "enabled": true },
                "flyerflipper.resize": { "enabled": true, "maxWidth": 640, "maxHeight": 480 }
              }
            }
            """);

        var settings = new JsonSettingsStore(SettingsPath).Load();

        Assert.Equal(1, settings.Version);
        Assert.Null(settings.Pipeline);
        Assert.Equal("Resize", settings.ActiveProcessorTab);
        Assert.Equal(640, settings.Processors!["flyerflipper.resize"].GetProperty("maxWidth").GetInt32());
    }

    [Fact]
    public void AStepWrittenBeforeSlice18b_LoadsWithNoOnOff_SoItIsReadFromItsOptions()
    {
        // Slice 18a wrote version 2 with on/off still inside each step's options (decision 32c).
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, """
            {
              "version": 2,
              "pipeline": [
                { "id": "8d3f8c1e-0b5a-4f7e-9a51-2c6c7e0f4a10", "type": "flyerflipper.grayscale", "options": { "enabled": true } }
              ]
            }
            """);

        var step = Assert.Single(new JsonSettingsStore(SettingsPath).Load().Pipeline!);

        Assert.Null(step.Enabled);
        Assert.True(step.Options.GetProperty("enabled").GetBoolean());
    }
}
