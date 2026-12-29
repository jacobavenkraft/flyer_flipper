using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Headless;

/// <summary><b>Detect from this image</b> on the Palette remap panel (Slice 24c).</summary>
public class PaletteDetectUiTests
{
    private static readonly RgbColor Red = new(200, 16, 32);
    private static readonly RgbColor DeepRed = new(120, 8, 16);
    private static readonly RgbColor Blue = new(24, 80, 208);
    private static readonly RgbColor Yellow = new(255, 216, 0);
    private static readonly RgbColor Green = new(0, 160, 64);
    private static readonly RgbColor White = new(255, 255, 255);

    /// <summary>Two images, the first current: deep red, white and green, then all green.</summary>
    private static async Task<(AppHarness App, Button Detect)> StartAsync()
    {
        var app = new AppHarness();
        var window = app.ShowWindow();
        app.PipelineList.SelectByName("Invert"); // a new step goes below the selected one
        app.PipelineList.AddOptions.Single(o => o.Name == "Palette remap").Command.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var detect = window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "DetectButton");
        Assert.False(detect.IsEffectivelyEnabled); // no images yet

        app.Loader.Images[Path.Combine(AppHarness.Folder, "image00.png")] = TestFlyer.Bands(60, 80, (DeepRed, 0.5), (White, 0.3), (Green, 0.2));
        app.Loader.Images[Path.Combine(AppHarness.Folder, "image01.png")] = TestFlyer.Bands(60, 80, (Green, 1));
        await app.LoadFolderAsync(2);
        Assert.True(detect.IsEffectivelyEnabled);
        return (app, detect);
    }

    private static async Task ClickAsync(AppHarness app, Button detect)
    {
        var before = app.PaletteRemapSettings.Current;
        detect.Command!.Execute(null);
        await AppHarness.WaitUntilAsync(() => detect.IsEffectivelyEnabled && !ReferenceEquals(before, app.PaletteRemapSettings.Current));
        Dispatcher.UIThread.RunJobs(); // the wait can end before the new rows are laid out
    }

    [AvaloniaFact]
    public async Task Detect_KeepsMatchingRows_RemovesOthers_AndAddsNewColoursOnKeep()
    {
        var (app, detect) = await StartAsync();
        using var _ = app;
        app.PaletteRemapSettings.Update(new PaletteRemapOptions([new(Red, Yellow), new(Blue, Red), new(White, Blue, keep: true)]));

        await ClickAsync(app, detect);

        Assert.Equal([new(DeepRed, Yellow), new(White, Blue, keep: true), new(Green)], app.PaletteRemapSettings.Current.Colors);
        Assert.Equal(3, app.Window!.GetVisualDescendants().OfType<CheckBox>().Count(c => c.Classes.Contains("keep")));
    }

    [AvaloniaFact]
    public async Task Detect_LooksAtTheSelectedImage()
    {
        var (app, detect) = await StartAsync();
        using var _ = app;
        app.Viewport.Select(1);

        await ClickAsync(app, detect);

        Assert.Equal([new(Green)], app.PaletteRemapSettings.Current.Colors);
    }

    [AvaloniaFact]
    public async Task Detect_FollowsMatchColoursIn()
    {
        var (app, detect) = await StartAsync();
        using var _ = app;
        app.StepOf(ProcessorTypeIds.Invert).IsEnabled = true; // above the remap
        app.Viewport.Select(1);

        await ClickAsync(app, detect);
        Assert.Equal([new(Green)], app.PaletteRemapSettings.Current.Colors);

        app.PaletteRemapSettings.Update(new PaletteRemapOptions([], matchColorsIn: PaletteMatching.ImageSoFar));
        await ClickAsync(app, detect);
        Assert.Equal([new(new RgbColor(255, 95, 191))], app.PaletteRemapSettings.Current.Colors);
    }

    [AvaloniaFact]
    public async Task AnUnreadableImage_ShowsWhy_AndLeavesTheListAlone()
    {
        var (app, detect) = await StartAsync();
        using var _ = app;
        app.Loader.Failing[Path.Combine(AppHarness.Folder, "image00.png")] = true;
        var before = app.PaletteRemapSettings.Current;
        var error = app.Window!.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "DetectErrorText");
        Assert.False(error.IsVisible);

        detect.Command!.Execute(null);
        await AppHarness.WaitUntilAsync(() => error.IsVisible);

        Assert.Contains("image00.png", error.Text);
        Assert.Same(before, app.PaletteRemapSettings.Current);

        app.Viewport.Select(1); // the message was about the other image
        Assert.False(error.IsVisible);
    }

    [AvaloniaFact]
    public void AdjustPerImage_IsASettingOfTheStep()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.PipelineList.AddOptions.Single(o => o.Name == "Palette remap").Command.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var adjust = window.GetVisualDescendants().OfType<RadioButton>().Single(r => Equals(r.Content, "Adjust per image"));

        adjust.Command!.Execute(adjust.CommandParameter);
        Assert.Equal(PaletteSource.AdjustPerImage, app.PaletteRemapSettings.Current.SourcePalette);

        app.PaletteRemapSettings.Update(new PaletteRemapOptions());
        Dispatcher.UIThread.RunJobs();
        Assert.False(adjust.IsChecked);
    }
}
