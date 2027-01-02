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

/// <summary>
/// The image keys work only while their view has the focus, and a view gets the focus when it is shown. What the keys do
/// is covered by <see cref="MainWindowKeyboardTests"/> and <see cref="ThumbnailGridKeyboardTests"/>.
/// </summary>
public class ImageKeysTests
{
    private static readonly PhysicalKey[] Keys =
    [
        PhysicalKey.End, PhysicalKey.Home, PhysicalKey.ArrowRight, PhysicalKey.ArrowDown, PhysicalKey.PageDown, PhysicalKey.ArrowLeft,
    ];

    [AvaloniaFact]
    public async Task TheShownView_HasTheFocus()
    {
        using var app = new AppHarness();
        var window = await ShowAsync(app);
        Assert.IsType<ThumbnailGridView>(Focused(window));

        Press(window, PhysicalKey.Enter);
        Assert.Equal(ViewportMode.Single, app.Viewport.Mode);
        Assert.IsType<SingleImageView>(Focused(window));

        Press(window, PhysicalKey.Escape);
        Assert.Equal(ViewportMode.Grid, app.Viewport.Mode);
        Assert.IsType<ThumbnailGridView>(Focused(window));

        Press(window, PhysicalKey.Tab, RawInputModifiers.Shift);
        Assert.IsNotType<ThumbnailGridView>(Focused(window));
        Assert.NotNull(Focused(window));
    }

    /// <summary>Every control that Tab reaches outside the view keeps its keys: none of them moves through the images.</summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WithTheFocusAnywhereElse_TheKeysDoNotMoveThroughTheImages(bool single)
    {
        using var app = new AppHarness();
        var window = await ShowAsync(app);
        app.Viewport.Select(2);
        if (single)
        {
            app.Viewport.ShowSingle(2);
        }

        Tick();
        var view = Focused(window);

        var stops = new List<Control>();
        for (Press(window, PhysicalKey.Tab); !ReferenceEquals(Focused(window), view) && stops.Count < 60; Press(window, PhysicalKey.Tab))
        {
            stops.Add((Control)Focused(window)!);
        }

        var names = stops.Select(s => s.Name).ToList();
        Assert.Contains("MinimizeButton", names);
        Assert.Contains("MaximizeButton", names);
        Assert.Contains("CloseButton", names);
        Assert.Contains("FolderPathInput", names);
        Assert.Contains("LoadButton", names);
        Assert.Contains("FormatsButton", names);
        Assert.Contains("ModeInput", names);
        Assert.Contains(stops, s => s is MenuItem);

        foreach (var stop in stops.OrderBy(s => s is ListBoxItem)) // the steps list last: its keys change the settings shown
        {
            foreach (var key in Keys)
            {
                Assert.True(stop.Focus(), $"{stop.GetType().Name} {stop.Name} did not take the focus");
                Press(window, key);
                Assert.True(app.Viewport.CurrentIndex == 2, $"{key} on {stop.GetType().Name} {stop.Name} moved through the images");
            }
        }
    }

    /// <summary>An open list is in a popup, and has the focus.</summary>
    [AvaloniaFact]
    public async Task AnOpenDropDown_KeepsTheKeys()
    {
        using var app = new AppHarness();
        var window = await ShowAsync(app);
        var dropDown = window.GetVisualDescendants().OfType<ComboBox>().First(c => c.Name == "ModeInput");
        dropDown.Focus();
        dropDown.IsDropDownOpen = true;
        Tick();

        Press(window, PhysicalKey.ArrowRight);
        Press(window, PhysicalKey.Home);
        Press(window, PhysicalKey.ArrowDown);
        Press(window, PhysicalKey.Enter);

        Assert.Equal(1, dropDown.SelectedIndex);
        Assert.False(dropDown.IsDropDownOpen);
        Assert.Equal(0, app.Viewport.CurrentIndex);
        Assert.Equal(ViewportMode.Grid, app.Viewport.Mode);
    }

    [AvaloniaFact]
    public async Task InSingleView_ClickingTheImageOrAChevron_GivesTheViewTheFocus()
    {
        using var app = new AppHarness();
        var window = await ShowAsync(app);
        app.Viewport.ShowSingle(3);
        Tick();
        var view = window.GetVisualDescendants().OfType<SingleImageView>().Single();
        var box = window.GetVisualDescendants().OfType<TextBox>().First(t => t.Name == "FolderPathInput");

        box.Focus();
        Click(window, view, new Point(view.Bounds.Width / 2, view.Bounds.Height / 4));
        Assert.Same(view, Focused(window));

        box.Focus();
        Click(window, view, new Point(view.Bounds.Width - 40, view.Bounds.Height / 2)); // to the last image, which hides the chevron
        Assert.Equal(4, app.Viewport.CurrentIndex);
        Assert.Same(view, Focused(window));
        Press(window, PhysicalKey.ArrowLeft);
        Assert.Equal(3, app.Viewport.CurrentIndex);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WithAModifier_TheKeysAreLeftAlone(bool single)
    {
        using var app = new AppHarness();
        var window = await ShowAsync(app);
        if (single)
        {
            app.Viewport.ShowSingle(0);
            Tick();
        }

        Press(window, PhysicalKey.ArrowRight, RawInputModifiers.Control);
        Press(window, PhysicalKey.ArrowRight, RawInputModifiers.Shift);
        Assert.Equal(0, app.Viewport.CurrentIndex);

        Press(window, PhysicalKey.ArrowRight);
        Assert.Equal(1, app.Viewport.CurrentIndex);
    }

    private static async Task<Window> ShowAsync(AppHarness app)
    {
        var window = app.ShowWindow();
        await app.LoadFolderAsync(5);
        app.PipelineList.SelectByName("Resize");
        Tick();
        Assert.Equal(0, app.Viewport.CurrentIndex);
        return window;
    }

    private static IInputElement? Focused(Window window) => window.FocusManager!.GetFocusedElement();

    private static void Click(Window window, Visual target, Point at)
    {
        var point = target.TranslatePoint(at, window)!.Value;
        window.MouseMove(point);
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Tick();
    }

    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
        Tick();
    }

    private static void Tick()
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }
}
