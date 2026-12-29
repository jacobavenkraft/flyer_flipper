using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.Tests.Headless;

namespace FlyerFlipper.Tests.Behaviors;

/// <summary>
/// Which controls keep the image keys for themselves. What the keys do is covered by <see cref="MainWindowKeyboardTests"/>
/// and <see cref="ThumbnailGridKeyboardTests"/>.
/// </summary>
public class ImageKeysTests
{
    [AvaloniaTheory]
    [InlineData("StepList")]
    [InlineData("ModeInput")] // a drop-down, in the Resize panel
    [InlineData("FolderPathInput")]
    [InlineData("_File")]
    public async Task InTheGrid_AControlThatUsesTheKeysItself_KeepsThem(string name)
    {
        using var app = new AppHarness();
        var window = await ShowAsync(app);
        Focus(window, name);

        foreach (var key in new[] { PhysicalKey.End, PhysicalKey.ArrowDown, PhysicalKey.ArrowRight, PhysicalKey.PageDown })
        {
            Press(window, key);
        }

        Assert.Equal(0, app.Viewport.CurrentIndex);
    }

    /// <summary>An open list is in a popup, outside the drop-down's own visual tree, and has the focus.</summary>
    [AvaloniaFact]
    public async Task InTheGrid_AnOpenDropDown_KeepsTheKeys()
    {
        using var app = new AppHarness();
        var window = await ShowAsync(app);
        Focus(window, "ModeInput");
        var dropDown = window.GetVisualDescendants().OfType<ComboBox>().First(c => c.Name == "ModeInput");
        Assert.Equal(0, dropDown.SelectedIndex);
        dropDown.IsDropDownOpen = true;
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();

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
    public async Task InTheGrid_AButtonKeepsEnter_ButNotTheArrows()
    {
        using var app = new AppHarness();
        var window = await ShowAsync(app);
        Focus(window, "BrowseButton");

        Press(window, PhysicalKey.Enter);
        Assert.Equal(ViewportMode.Grid, app.Viewport.Mode);

        Press(window, PhysicalKey.ArrowRight);
        Assert.Equal(1, app.Viewport.CurrentIndex);
    }

    [AvaloniaFact]
    public async Task InSingleView_EscapeGoesBack_EvenFromATextBox()
    {
        using var app = new AppHarness();
        var window = await ShowAsync(app);
        app.Viewport.ShowSingle(1);
        Dispatcher.UIThread.RunJobs();
        Focus(window, "FolderPathInput");

        Press(window, PhysicalKey.Escape);

        Assert.Equal(ViewportMode.Grid, app.Viewport.Mode);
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
            Dispatcher.UIThread.RunJobs();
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
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, app.Viewport.CurrentIndex);
        return window;
    }

    /// <summary>Focuses the first control with this name, or the menu item with that header.</summary>
    private static void Focus(Window window, string name)
    {
        var control = window.GetVisualDescendants().OfType<Control>()
            .First(c => c.Name == name || (c is MenuItem { Header: string header } && header == name));
        var target = control is ListBox list ? list.ContainerFromIndex(list.SelectedIndex)! : control;
        Assert.True(target.Focus());
        Dispatcher.UIThread.RunJobs();
    }

    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
        Dispatcher.UIThread.RunJobs();
    }
}
