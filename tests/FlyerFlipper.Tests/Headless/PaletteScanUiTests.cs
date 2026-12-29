using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Headless;

/// <summary><b>Scan images</b> on the Palette remap panel (Slice 24d).</summary>
public class PaletteScanUiTests
{
    private static readonly RgbColor Red = new(200, 16, 32);
    private static readonly RgbColor DeepRed = new(120, 8, 16);
    private static readonly RgbColor LightRed = new(240, 70, 80);
    private static readonly RgbColor Blue = new(24, 80, 208);
    private static readonly RgbColor Yellow = new(255, 216, 0);
    private static readonly RgbColor White = new(255, 255, 255);

    private static T Find<T>(AppHarness app, string name)
        where T : Control
        => app.Window!.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    /// <summary>Three images with a deep, a middle and a light red on white; the step in the averaging mode.</summary>
    private static async Task<AppHarness> StartAsync()
    {
        var app = new AppHarness();
        app.ShowWindow();
        app.PipelineList.SelectByName("Invert"); // a new step goes below the selected one
        app.PipelineList.AddOptions.Single(o => o.Name == "Palette remap").Command.Execute(null);
        app.PaletteRemapSettings.Update(new PaletteRemapOptions([new(Red, Yellow), new(Blue, Red)], sourcePalette: PaletteSource.AverageOfImages));
        Dispatcher.UIThread.RunJobs();
        Assert.False(Find<Button>(app, "ScanButton").IsEffectivelyEnabled); // no images yet

        RgbColor[] reds = [DeepRed, Red, LightRed];
        for (var i = 0; i < reds.Length; i++)
        {
            app.Loader.Images[PathOf(i)] = TestFlyer.Bands(60, 80, (reds[i], 0.6), (White, 0.4));
        }

        await app.LoadFolderAsync(3);
        Assert.True(Find<Button>(app, "ScanButton").IsEffectivelyEnabled);
        return app;
    }

    private static string PathOf(int image) => Path.Combine(AppHarness.Folder, $"image{image:D2}.png");

    private static async Task ScanAsync(AppHarness app)
    {
        Find<Button>(app, "ScanButton").Command!.Execute(null);
        await AppHarness.WaitUntilAsync(() => Find<TextBlock>(app, "ScanStatusText").Text is { } t && !t.StartsWith("Scanning", StringComparison.Ordinal));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public async Task Scan_ListsAverages_KeepingMatchingRows_AndShowsTheirRanges()
    {
        using var app = await StartAsync();

        await ScanAsync(app);

        var colors = app.PaletteRemapSettings.Current.Colors;
        Assert.Equal(2, colors.Count); // red matched, blue gone, white new
        Assert.Equal((Yellow, false, DeepRed, LightRed), (colors[0].Target, colors[0].Keep, colors[0].Range!.Darkest, colors[0].Range!.Lightest));
        Assert.Equal((White, true), (colors[1].Source, colors[1].Keep));
        Assert.Equal("Scanned 3 images.", Find<TextBlock>(app, "ScanStatusText").Text);
        Assert.Equal(2, Strips(app).Count(s => s.IsEffectivelyVisible));

        // A colour picked by hand is no longer the one that was found.
        app.Window!.GetVisualDescendants().OfType<ColorPicker>().First(p => p.Classes.Contains("source")).Color = Color.FromRgb(1, 2, 3);
        await AppHarness.WaitUntilAsync(() => app.PaletteRemapSettings.Current.Colors[0].Source == new RgbColor(1, 2, 3));
        Assert.Null(app.PaletteRemapSettings.Current.Colors[0].Range);
        Assert.NotNull(app.PaletteRemapSettings.Current.Colors[1].Range);
        Assert.Equal(1, Strips(app).Count(s => s.IsEffectivelyVisible));
    }

    private static Border[] Strips(AppHarness app)
        => [.. app.Window!.GetVisualDescendants().OfType<Border>().Where(b => b.Classes.Contains("range"))];

    [AvaloniaFact]
    public async Task Detect_DropsTheRanges()
    {
        using var app = await StartAsync();
        await ScanAsync(app);

        Find<Button>(app, "DetectButton").Command!.Execute(null);
        await AppHarness.WaitUntilAsync(() => app.PaletteRemapSettings.Current.Colors[0].Source == DeepRed);

        Assert.All(app.PaletteRemapSettings.Current.Colors, c => Assert.Null(c.Range));
    }

    [AvaloniaFact]
    public async Task UnreadableImages_AreCounted_AndIfThatIsAll_TheListStays()
    {
        using var app = await StartAsync();
        app.Loader.Failing[PathOf(0)] = true;
        await ScanAsync(app);
        Assert.Equal("Scanned 2 images, 1 couldn't be read.", Find<TextBlock>(app, "ScanStatusText").Text);
        Assert.Equal(Red, app.PaletteRemapSettings.Current.Colors[0].Range!.Darkest);

        app.Loader.Failing[PathOf(1)] = app.Loader.Failing[PathOf(2)] = true;
        var before = app.PaletteRemapSettings.Current;
        await ScanAsync(app);
        Assert.Equal("None of the images could be read.", Find<TextBlock>(app, "ScanStatusText").Text);
        Assert.Same(before, app.PaletteRemapSettings.Current);
    }

    [AvaloniaFact]
    public async Task Scan_FollowsMatchColoursIn()
    {
        using var app = await StartAsync();
        app.StepOf(ProcessorTypeIds.Invert).IsEnabled = true; // above the remap
        app.PaletteRemapSettings.Update(new PaletteRemapOptions([], matchColorsIn: PaletteMatching.ImageSoFar, sourcePalette: PaletteSource.AverageOfImages));

        await ScanAsync(app);

        Assert.Contains(app.PaletteRemapSettings.Current.Colors, c => c.Source == new RgbColor(0, 0, 0)); // white, inverted
        Assert.DoesNotContain(app.PaletteRemapSettings.Current.Colors, c => c.Source == White);
    }

    [AvaloniaFact]
    public void RemovingAStepWithoutSettings_LeavesTheListWorking()
    {
        using var app = new AppHarness();
        app.ShowWindow();
        app.PipelineList.SelectByName("Invert"); // its panel has no view model and inherits the list's
        Dispatcher.UIThread.RunJobs();
        var count = app.PipelineList.Items.Count;

        app.PipelineList.RemoveSelectedCommand.Execute(null);
        app.PipelineList.AddOptions.Single(o => o.Name == "Palette remap").Command.Execute(null);

        Assert.Equal(count, app.PipelineList.Items.Count);
    }

    [AvaloniaFact]
    public async Task AScan_GoesOnWhileAnotherStepIsSelected()
    {
        using var app = await StartAsync();
        var settings = app.PaletteRemapSettings;

        Find<Button>(app, "ScanButton").Command!.Execute(null);
        app.PipelineList.SelectByName("Invert");

        await AppHarness.WaitUntilAsync(() => settings.Current.Colors[0].Range is not null);
    }

    [AvaloniaTheory]
    [InlineData("cancel")]
    [InlineData("other mode")]
    [InlineData("other matching")]
    [InlineData("other folder")]
    [InlineData("step removed")]
    public async Task AStoppedScan_ChangesNoColours(string how)
    {
        using var app = await StartAsync();
        await AppHarness.WaitUntilAsync(() => app.Loader.TotalLoads >= 3); // the thumbnails
        using var gate = new ManualResetEventSlim();
        app.Loader.Gate = gate;
        var settings = app.PaletteRemapSettings;
        var scan = Find<Button>(app, "ScanButton");
        var command = (CommunityToolkit.Mvvm.Input.IAsyncRelayCommand)scan.Command!;
        try
        {
            command.Execute(null);
            Dispatcher.UIThread.RunJobs();
            Assert.False(scan.IsEffectivelyEnabled);
            Assert.True(Find<Button>(app, "CancelScanButton").IsEffectivelyVisible);
            Assert.StartsWith("Scanning", Find<TextBlock>(app, "ScanStatusText").Text);

            switch (how)
            {
                case "cancel":
                    Find<Button>(app, "CancelScanButton").Command!.Execute(null);
                    break;
                case "other mode":
                    settings.Update(new PaletteRemapOptions(settings.Current.Colors));
                    break;
                case "other matching":
                    settings.Update(new PaletteRemapOptions(settings.Current.Colors, matchColorsIn: PaletteMatching.ImageSoFar, sourcePalette: PaletteSource.AverageOfImages));
                    break;
                case "other folder":
                    await app.LoadFolderAsync(2);
                    break;
                default:
                    app.PipelineList.RemoveSelectedCommand.Execute(null);
                    break;
            }

            await AppHarness.WaitUntilAsync(() => !command.IsRunning); // while loading is still held up
        }
        finally
        {
            app.Loader.Gate = null;
            gate.Set();
        }

        Dispatcher.UIThread.RunJobs();
        Assert.Equal([new(Red, Yellow), new(Blue, Red)], settings.Current.Colors);
        await AppHarness.WaitUntilAsync(() => Enumerable.Range(0, app.Store.Images.Count).All(i => app.Store.GetThumbnail(i).Image is not null));
    }
}
