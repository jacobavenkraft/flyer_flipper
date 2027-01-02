using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Tests.Headless;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Behaviors;

/// <summary>The click that closes an open list or menu isn't used up by that: it also goes to what was clicked.</summary>
public class ClosingClickTests
{
    [AvaloniaTheory]
    [InlineData("FormatsButton")]
    [InlineData("ModeInput")]
    [InlineData("AddButton")]
    [InlineData("PresetsMenuButton")]
    [InlineData("File")]
    public async Task ClickingAThumbnail_ClosesTheList_SelectsTheThumbnail_AndFocusesTheGrid(string name)
    {
        using var app = new AppHarness();
        var (window, opener) = await ShowAsync(app, name);
        Click(window, opener, new Point(8, 8));
        Assert.True(IsOpen(opener));

        var cell = window.GetVisualDescendants().OfType<Border>()
            .Single(b => b.Classes.Contains("thumbnail") && b.DataContext is UI.ViewModels.ThumbnailItemViewModel { Index: 2 });
        Click(window, cell, new Point(90, 100));

        Assert.False(IsOpen(opener));
        Assert.Equal(2, app.Viewport.CurrentIndex);
        Assert.IsType<ThumbnailGridView>(window.FocusManager!.GetFocusedElement());

        window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        Tick();
        Assert.Equal(3, app.Viewport.CurrentIndex);
    }

    [AvaloniaTheory]
    [InlineData("FormatsButton")]
    [InlineData("ModeInput")]
    [InlineData("AddButton")]
    [InlineData("PresetsMenuButton")]
    [InlineData("File")]
    public async Task ClickingWhatOpenedTheList_ClosesIt(string name)
    {
        using var app = new AppHarness();
        var (window, opener) = await ShowAsync(app, name);

        for (var i = 0; i < 2; i++)
        {
            Click(window, opener, new Point(8, 8));
            Assert.True(IsOpen(opener));
            Click(window, opener, new Point(20, 10));
            Assert.False(IsOpen(opener));
        }
    }

    [AvaloniaFact]
    public async Task PointingAtAnotherMenu_StillSwitchesToIt()
    {
        using var app = new AppHarness();
        var (window, file) = await ShowAsync(app, "File");
        var view = window.GetVisualDescendants().OfType<MenuItem>().ElementAt(1);
        Click(window, file, new Point(8, 8));

        window.MouseMove(view.TranslatePoint(new Point(8, 8), window)!.Value);
        Tick();

        Assert.False(IsOpen(file));
        Assert.True(IsOpen(view));
    }

    private static async Task<(Window Window, Control Opener)> ShowAsync(AppHarness app, string name)
    {
        var window = app.ShowWindow();
        await app.LoadFolderAsync(5);
        app.PipelineList.SelectByName("Resize");
        Tick();
        var opener = name == "File"
            ? window.GetVisualDescendants().OfType<MenuItem>().First()
            : window.GetVisualDescendants().OfType<Control>().First(c => c.Name == name);
        return (window, opener);
    }

    private static bool IsOpen(Control opener) => opener switch
    {
        ComboBox box => box.IsDropDownOpen,
        MenuItem item => item.IsSubMenuOpen,
        ToggleButton formats => formats.IsChecked == true,
        Button { Flyout: { } flyout } => flyout.IsOpen,
        _ => throw new ArgumentException(opener.ToString()),
    };

    private static void Click(Window window, Visual target, Point at)
    {
        var point = target.TranslatePoint(at, window)!.Value;
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Tick();
    }

    private static void Tick()
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }
}
