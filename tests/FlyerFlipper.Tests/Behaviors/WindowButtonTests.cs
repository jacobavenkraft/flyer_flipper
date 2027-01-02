using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Tests.Headless;
using FlyerFlipper.UI.Behaviors;
using FlyerFlipper.UI.Views;
using Shapes = Avalonia.Controls.Shapes;

namespace FlyerFlipper.Tests.Behaviors;

/// <summary>The title bar's buttons in any window. <see cref="CaptionBarTests"/> covers them in the main window.</summary>
public class WindowButtonTests
{
    [AvaloniaTheory]
    [InlineData(WindowState.Normal, false)]
    [InlineData(WindowState.Maximized, true)]
    [InlineData(WindowState.FullScreen, true)]
    public void TheMaximizeButton_ShowsWhatItWillDo(WindowState state, bool restores)
    {
        var (window, bar) = Show(canResize: true);

        window.WindowState = state;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(restores ? "Restore Down" : "Maximize", ToolTip.GetTip(Find<Button>(bar, "MaximizeButton")));
        Assert.Equal(!restores, Find<Shapes.Path>(bar, "MaximizeGlyph").IsVisible);
        Assert.Equal(restores, Find<Shapes.Path>(bar, "RestoreGlyph").IsVisible);

        window.WindowState = WindowState.Normal;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Maximize", ToolTip.GetTip(Find<Button>(bar, "MaximizeButton")));
        window.Close();
    }

    [AvaloniaFact]
    public void TheMaximizeButton_LeavesAWindowThatCannotBeResizedAlone()
    {
        var (window, bar) = Show(canResize: false);

        Click(Find<Button>(bar, "MaximizeButton"));

        Assert.Equal(WindowState.Normal, window.WindowState);
        window.Close();
    }

    [AvaloniaFact]
    public void ATitleBarMovedToAnotherWindow_WorksThatOne()
    {
        var (first, bar) = Show(canResize: true);
        first.WindowState = WindowState.Maximized;
        Dispatcher.UIThread.RunJobs();
        first.Content = null;
        var second = new Window { Title = "Second", Content = bar };
        second.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Second", Find<TextBlock>(bar, "TitleText").Text);
        Assert.True(Find<Shapes.Path>(bar, "MaximizeGlyph").IsVisible);

        Click(Find<Button>(bar, "MinimizeButton"));

        Assert.Equal(WindowState.Minimized, second.WindowState);
        Assert.Equal(WindowState.Maximized, first.WindowState);
        second.Close();
        first.Close();
    }

    [AvaloniaFact]
    public void WithTheActionRemoved_TheButtonDoesNothing()
    {
        var button = new Button();
        WindowButton.SetAction(button, WindowButtonAction.Minimize);
        WindowButton.SetAction(button, WindowButtonAction.Close); // replaces the first
        var window = new Window { Content = button };
        window.Show();

        WindowButton.SetAction(button, null);
        Click(button);
        Assert.True(window.IsVisible);
        Assert.Equal(WindowState.Normal, window.WindowState);

        WindowButton.SetAction(button, WindowButtonAction.Close);
        Click(button);
        Assert.False(window.IsVisible);
    }

    private static (Window Window, CaptionBar Bar) Show(bool canResize)
    {
        var bar = new CaptionBar();
        var window = new Window { Title = "First", CanResize = canResize, Content = bar };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("First", Find<TextBlock>(bar, "TitleText").Text);
        return (window, bar);
    }

    private static T Find<T>(Visual root, string name)
        where T : Control
        => root.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    private static void Click(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }
}
