using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.UI.Behaviors;

namespace FlyerFlipper.Tests.Behaviors;

/// <summary><see cref="ListRows"/> and <see cref="InPlaceEdit"/> in a list that isn't the steps list.</summary>
public class ListRowsTests
{
    [AvaloniaFact]
    public void DoubleClickingARow_RunsTheCommand_ButNotOnAButtonInIt_NorBelowTheRows()
    {
        var runs = 0;
        var button = new Button { Content = "Button" };
        var text = new TextBlock { Text = "Text" };
        var (window, list, _) = Show(text, button);
        ListRows.SetDoubleClickCommand(list, new RelayCommand(() => runs++));

        DoubleClick(window, Centre(window, button));
        DoubleClick(window, list.TranslatePoint(new Point(50, list.Bounds.Height - 5), window)!.Value);
        Assert.Equal(0, runs);

        DoubleClick(window, Centre(window, text));
        Assert.Equal(1, runs);
        Assert.Equal(0, list.SelectedIndex);

        ListRows.SetDoubleClickCommand(list, null);
        DoubleClick(window, Centre(window, text));
        Assert.Equal(1, runs);
        window.Close();
    }

    [AvaloniaFact]
    public void KeepFocus_GivesItToTheSelectedRow_WhenTheFocusedControlGoesAway_ButNotWhenTheUserMovesIt()
    {
        var button = new Button { Content = "Button" };
        var (window, list, outside) = Show(new TextBlock { Text = "Text" }, button);
        ListRows.SetKeepFocus(list, true);
        list.SelectedIndex = 0;
        button.Focus();
        Dispatcher.UIThread.RunJobs();

        button.IsVisible = false;
        Dispatcher.UIThread.RunJobs();
        Assert.Same(list.ContainerFromIndex(0), window.FocusManager!.GetFocusedElement());

        outside.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(outside.IsFocused);
        window.Close();
    }

    [AvaloniaFact]
    public void AnInPlaceBox_RunsItsCommands_UntilTheyAreRemoved()
    {
        var (commits, cancels) = (0, 0);
        var box = new TextBox { Text = "Name", IsVisible = false };
        var (window, list, outside) = Show(box);
        InPlaceEdit.SetCommitCommand(box, new RelayCommand(() => commits++));
        InPlaceEdit.SetCancelCommand(box, new RelayCommand(() => cancels++));

        box.IsVisible = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(box.IsFocused);
        Assert.Equal("Name", box.SelectedText);

        outside.Focus();
        Assert.Equal((1, 0), (commits, cancels));

        box.Focus();
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Assert.Equal(1, cancels);
        Assert.Same(list.ContainerFromIndex(0), window.FocusManager!.GetFocusedElement());

        InPlaceEdit.SetCommitCommand(box, null);
        var before = commits;
        box.Focus();
        outside.Focus();
        Assert.Equal(before, commits);
        window.Close();
    }

    private static (Window Window, ListBox List, Button Outside) Show(params Control[] rows)
    {
        var list = new ListBox { Height = 300 };
        foreach (var row in rows)
        {
            list.Items.Add(new ListBoxItem { Content = row });
        }

        var outside = new Button { Content = "Outside" };
        var window = new Window { Width = 400, Height = 400, Content = new StackPanel { Children = { list, outside } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, list, outside);
    }

    private static Point Centre(Window window, Control control)
        => control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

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
