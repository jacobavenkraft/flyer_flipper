using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.Tests.Headless;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Behaviors;

/// <summary>Where the focus goes after the menu bar, opened as the user does: with Alt and a letter, or the mouse.</summary>
public class MenuFocusTests
{
    [AvaloniaFact]
    public async Task AfterAltFAndTwoEscapes_TheArrowsMoveTheGridAgain()
    {
        using var app = new AppHarness();
        var window = await ShowAsync(app);
        var grid = window.GetVisualDescendants().OfType<ThumbnailGridView>().First();
        grid.Focus();

        var file = PressAltF(window);
        Assert.True(file.IsSubMenuOpen);
        Press(window, PhysicalKey.Escape);
        Assert.False(file.IsSubMenuOpen);
        Press(window, PhysicalKey.Escape);
        Assert.Same(grid, window.FocusManager!.GetFocusedElement());

        Press(window, PhysicalKey.ArrowRight);
        Press(window, PhysicalKey.ArrowDown);
        Assert.Equal(1, app.Viewport.CurrentIndex);
        Assert.False(file.IsSubMenuOpen);
    }

    [AvaloniaFact]
    public async Task AfterAClickAndEscape_TheFocusGoesBackToTheTextBox()
    {
        using var app = new AppHarness();
        var window = await ShowAsync(app);
        var box = window.GetVisualDescendants().OfType<TextBox>().First(t => t.Name == "FolderPathInput");
        box.Focus();
        Click(window, File(window));
        Assert.True(File(window).IsSubMenuOpen);
        Press(window, PhysicalKey.Escape);

        Assert.Same(box, window.FocusManager!.GetFocusedElement());
    }

    [AvaloniaFact]
    public async Task InSingleView_AltFOpensTheMenu_AndTheViewGetsTheFocusBack()
    {
        using var app = new AppHarness();
        var window = await ShowAsync(app);
        app.Viewport.ShowSingle(1);
        Tick();

        Assert.True(PressAltF(window).IsSubMenuOpen);
        Press(window, PhysicalKey.Escape);
        Press(window, PhysicalKey.Escape);
        Assert.Equal(ViewportMode.Single, app.Viewport.Mode);
        Assert.IsType<SingleImageView>(window.FocusManager!.GetFocusedElement());

        Press(window, PhysicalKey.ArrowRight);
        Assert.Equal(2, app.Viewport.CurrentIndex);
        Press(window, PhysicalKey.Escape);
        Assert.Equal(ViewportMode.Grid, app.Viewport.Mode);
    }

    private static async Task<Window> ShowAsync(AppHarness app)
    {
        var window = app.ShowWindow();
        await app.LoadFolderAsync(5);
        Tick();
        return window;
    }

    private static MenuItem File(Window window) => window.GetVisualDescendants().OfType<MenuItem>().First(m => m.Header is "_File");

    private static void Click(Window window, Control control)
    {
        var point = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Tick();
    }

    private static MenuItem PressAltF(Window window)
    {
        window.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null);
        window.KeyPress(Key.F, RawInputModifiers.Alt, PhysicalKey.F, "f");
        window.KeyRelease(Key.F, RawInputModifiers.Alt, PhysicalKey.F, "f");
        window.KeyRelease(Key.LeftAlt, RawInputModifiers.None, PhysicalKey.AltLeft, null);
        Tick();
        return File(window);
    }

    private static void Press(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Tick();
    }

    private static void Tick()
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }
}
