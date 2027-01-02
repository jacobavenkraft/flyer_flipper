using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Tests.Headless;

namespace FlyerFlipper.Tests.Behaviors;

/// <summary>Renaming a step in its row. <see cref="PipelineListUiTests"/> covers the basics: F2, Enter, typing and clicking away.</summary>
public class InPlaceEditTests
{
    [AvaloniaTheory]
    [InlineData(PhysicalKey.Tab, RawInputModifiers.None, "Ripple")]
    [InlineData(PhysicalKey.Tab, RawInputModifiers.Shift, "Ripple")]
    [InlineData(PhysicalKey.Enter, RawInputModifiers.None, "Ripple")]
    [InlineData(PhysicalKey.Escape, RawInputModifiers.None, null)]
    public void FinishingWithAKey_GivesTheRowTheFocus(PhysicalKey key, RawInputModifiers modifiers, string? label)
    {
        using var app = new AppHarness();
        var (window, list, _) = StartRenamingWarp(app);
        window.KeyTextInput("Ripple");

        Press(window, key, modifiers);

        Assert.Equal(label, app.StepOf(ProcessorTypeIds.Warp).Label);
        Assert.False(app.PipelineList.IsRenaming);
        Assert.Same(list.ContainerFromIndex(5), window.FocusManager!.GetFocusedElement());
    }

    [AvaloniaTheory]
    [InlineData(PhysicalKey.ArrowUp)]
    [InlineData(PhysicalKey.ArrowDown)]
    [InlineData(PhysicalKey.PageUp)]
    [InlineData(PhysicalKey.Home)]
    [InlineData(PhysicalKey.End)]
    [InlineData(PhysicalKey.F2)]
    public void TheListsKeys_StayInTheBox(PhysicalKey key)
    {
        using var app = new AppHarness();
        var (window, list, box) = StartRenamingWarp(app);
        window.KeyTextInput("Ripple");

        Press(window, key);

        Assert.Equal(5, list.SelectedIndex);
        Assert.True(box.IsFocused);
        Assert.Equal("Ripple", box.Text);
    }

    [AvaloniaFact]
    public void DoubleClickingInTheBox_KeepsWhatWasTyped()
    {
        using var app = new AppHarness();
        var (window, _, box) = StartRenamingWarp(app);
        window.KeyTextInput("Ripple");

        DoubleClick(window, box.TranslatePoint(new Point(12, box.Bounds.Height / 2), window)!.Value);

        Assert.True(app.PipelineList.IsRenaming);
        Assert.True(box.IsFocused);
        Assert.Equal("Ripple", box.Text);
        Assert.Equal("Ripple", box.SelectedText); // the word, as in any text box
    }

    [AvaloniaFact]
    public void ClickingAnotherRow_KeepsTheName_AndSelectsThatRow()
    {
        using var app = new AppHarness();
        var (window, list, _) = StartRenamingWarp(app);
        window.KeyTextInput("Ripple");

        var other = list.ContainerFromIndex(1)!;
        var at = other.TranslatePoint(new Point(other.Bounds.Width - 10, other.Bounds.Height / 2), window)!.Value;
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Ripple", app.StepOf(ProcessorTypeIds.Warp).Label);
        Assert.Equal(1, list.SelectedIndex);
        Assert.Same(other, window.FocusManager!.GetFocusedElement());
    }

    [AvaloniaFact]
    public void RenamingASecondTime_StartsFromTheNewName_AllSelected()
    {
        using var app = new AppHarness();
        var (window, _, box) = StartRenamingWarp(app);
        window.KeyTextInput("Ripple");
        Press(window, PhysicalKey.Enter);

        Press(window, PhysicalKey.F2);

        Assert.True(box.IsFocused);
        Assert.Equal("Ripple", box.SelectedText);
    }

    private static (Window Window, ListBox List, TextBox Box) StartRenamingWarp(AppHarness app)
    {
        var window = app.ShowWindow();
        var list = window.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "StepList");
        Assert.True(app.PipelineList.SelectByName("Warp"));
        Dispatcher.UIThread.RunJobs();
        list.ContainerFromIndex(5)!.Focus();
        Press(window, PhysicalKey.F2);
        var box = list.GetVisualDescendants().OfType<TextBox>().Single(t => t.IsEffectivelyVisible);
        Assert.True(box.IsFocused);
        return (window, list, box);
    }

    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    private static void DoubleClick(Window window, Point at)
    {
        for (var i = 0; i < 2; i++)
        {
            window.MouseDown(at, MouseButton.Left);
            window.MouseUp(at, MouseButton.Left);
        }

        Dispatcher.UIThread.RunJobs();
    }
}
