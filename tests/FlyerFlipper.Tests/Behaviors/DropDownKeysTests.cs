using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.Tests.Headless;

namespace FlyerFlipper.Tests.Behaviors;

/// <summary>The keys of the Formats drop-down, and Escape in any open list or menu in single view.</summary>
public class DropDownKeysTests
{
    [AvaloniaFact]
    public async Task Formats_UpAndDown_MoveThroughTheList_AndStopAtTheEnds()
    {
        using var app = new AppHarness();
        var (window, button) = await ShowAsync(app);
        Press(window, PhysicalKey.Space);
        Assert.True(button.IsChecked);

        Assert.Equal(["JPG", "PNG", "BMP", "WebP", "WebP"], PressAndRead(window, PhysicalKey.ArrowDown, 5));
        Assert.Equal(["BMP", "PNG", "JPG", "JPG"], PressAndRead(window, PhysicalKey.ArrowUp, 4));
        Assert.Equal(0, app.Viewport.CurrentIndex);
        Assert.True(button.IsChecked);
    }

    [AvaloniaFact]
    public async Task Formats_UpFromTheButton_GoesToTheLast()
    {
        using var app = new AppHarness();
        var (window, _) = await ShowAsync(app);
        Press(window, PhysicalKey.Space);

        Assert.Equal(["WebP"], PressAndRead(window, PhysicalKey.ArrowUp, 1));
    }

    [AvaloniaFact]
    public async Task Formats_SpaceTogglesTheFocusedFormat_AndEscapeClosesTheList()
    {
        using var app = new AppHarness();
        var (window, button) = await ShowAsync(app);
        Press(window, PhysicalKey.Space);
        Press(window, PhysicalKey.ArrowDown);
        Press(window, PhysicalKey.ArrowDown);

        Press(window, PhysicalKey.Space);
        Press(window, PhysicalKey.Escape);

        Assert.False(button.IsChecked);
        Assert.Same(button, window.FocusManager!.GetFocusedElement());
        Assert.Contains(":focus-visible", button.Classes);
        Assert.Equal("JPG, BMP, WebP", window.GetVisualDescendants().OfType<TextBlock>().First(t => t.Name == "FormatsText").Text);
    }

    [AvaloniaFact]
    public async Task Formats_Closed_KeepsTheGridKeys()
    {
        using var app = new AppHarness();
        var (window, button) = await ShowAsync(app);

        Press(window, PhysicalKey.ArrowRight);
        Press(window, PhysicalKey.ArrowDown);
        Press(window, PhysicalKey.End);

        Assert.Equal(0, app.Viewport.CurrentIndex);
        Assert.False(button.IsChecked);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Formats_InSingleView_EscapeClosesOnlyTheList(bool focusInList)
    {
        using var app = new AppHarness();
        var (window, button) = await ShowAsync(app);
        app.Viewport.ShowSingle(1);
        Tick();
        button.Focus();
        Press(window, PhysicalKey.Space);
        Assert.True(button.IsChecked);
        if (focusInList)
        {
            Press(window, PhysicalKey.ArrowDown);
        }

        Press(window, PhysicalKey.Escape);
        Assert.False(button.IsChecked);
        Assert.Equal(ViewportMode.Single, app.Viewport.Mode);

        Press(window, PhysicalKey.Escape); // the focus is still on the control, not in the view
        Assert.Equal(ViewportMode.Single, app.Viewport.Mode);
    }

    [AvaloniaFact]
    public async Task ComboBox_InSingleView_EscapeClosesOnlyTheList()
    {
        using var app = new AppHarness();
        var (window, _) = await ShowAsync(app);
        app.PipelineList.SelectByName("Resize");
        app.Viewport.ShowSingle(1);
        Tick();
        var comboBox = window.GetVisualDescendants().OfType<ComboBox>().First(c => c.Name == "ModeInput");
        comboBox.Focus();
        comboBox.IsDropDownOpen = true;
        Tick();

        Press(window, PhysicalKey.Escape);
        Assert.False(comboBox.IsDropDownOpen);
        Assert.Equal(ViewportMode.Single, app.Viewport.Mode);

        Press(window, PhysicalKey.Escape); // the focus is still on the control, not in the view
        Assert.Equal(ViewportMode.Single, app.Viewport.Mode);
    }

    /// <summary>From an item, one Escape closes the menu and the next leaves the menu bar, as in any Windows program.</summary>
    [AvaloniaTheory]
    [InlineData(false, 1)]
    [InlineData(true, 2)]
    public async Task Menu_InSingleView_EscapeClosesIt_ThenGoesBack(bool focusOnItem, int pressesInMenu)
    {
        using var app = new AppHarness();
        var (window, _) = await ShowAsync(app);
        app.Viewport.ShowSingle(1);
        Tick();
        var file = window.GetVisualDescendants().OfType<MenuItem>().First(m => m.Header is "_File");
        file.Focus();
        file.Open();
        Tick();
        if (focusOnItem)
        {
            Press(window, PhysicalKey.ArrowDown);
        }

        Assert.True(file.IsSubMenuOpen);
        for (var i = 0; i < pressesInMenu; i++)
        {
            Press(window, PhysicalKey.Escape);
            Assert.False(file.IsSubMenuOpen);
            Assert.Equal(ViewportMode.Single, app.Viewport.Mode);
        }

        Press(window, PhysicalKey.Escape); // the view has the focus back
        Assert.Equal(ViewportMode.Grid, app.Viewport.Mode);
    }

    [AvaloniaTheory]
    [InlineData("AddButton")]
    [InlineData("PresetsMenuButton")]
    public async Task ButtonMenu_InSingleView_EscapeClosesOnlyTheMenu(string name)
    {
        using var app = new AppHarness();
        var (window, _) = await ShowAsync(app);
        app.Viewport.ShowSingle(1);
        Tick();
        var button = window.GetVisualDescendants().OfType<Button>().First(b => b.Name == name);
        button.Focus();
        Press(window, PhysicalKey.Space);
        Assert.True(button.Flyout!.IsOpen);

        Press(window, PhysicalKey.Escape);
        Assert.False(button.Flyout.IsOpen);
        Assert.Equal(ViewportMode.Single, app.Viewport.Mode);

        Press(window, PhysicalKey.Escape); // the focus is still on the control, not in the view
        Assert.Equal(ViewportMode.Single, app.Viewport.Mode);
    }

    /// <summary>Shows the grid with five images and the focus on the Formats button.</summary>
    private static async Task<(Window Window, ToggleButton Button)> ShowAsync(AppHarness app)
    {
        var window = app.ShowWindow();
        await app.LoadFolderAsync(5);
        Tick();
        var button = window.GetVisualDescendants().OfType<ToggleButton>().First(b => b.Name == "FormatsButton");
        Assert.True(button.Focus());
        Assert.Equal(0, app.Viewport.CurrentIndex);
        return (window, button);
    }

    /// <summary>The label of the focused check box after each press.</summary>
    private static string[] PressAndRead(Window window, PhysicalKey key, int times)
        => [.. Enumerable.Range(0, times).Select(_ =>
        {
            Press(window, key);
            return (window.FocusManager!.GetFocusedElement() as CheckBox)?.Content as string ?? "(no check box)";
        })];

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
