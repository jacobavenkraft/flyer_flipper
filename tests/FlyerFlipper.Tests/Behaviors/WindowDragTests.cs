using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Tests.Headless;
using FlyerFlipper.UI.Behaviors;
using FlyerFlipper.UI.Dialogs;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Behaviors;

/// <summary>
/// The move itself is the OS's and does nothing headlessly, so it needs a manual check. When it may start is
/// covered by <c>WindowChromeRulesTests.CanDrag</c>.
/// </summary>
public class WindowDragTests
{
    [AvaloniaFact]
    public void DoubleClick_MaximizesAndRestores()
    {
        var window = Show(canResize: true, isDragArea: true);

        DoubleClick(window);
        Assert.Equal(WindowState.Maximized, window.WindowState);

        DoubleClick(window);
        Assert.Equal(WindowState.Normal, window.WindowState);
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData(false, true)] // like the dialogs
    [InlineData(true, false)]
    public void DoubleClick_DoesNothing_WhenTheWindowHasAFixedSize_OrThePropertyIsOff(bool canResize, bool isDragArea)
    {
        var window = Show(canResize, isDragArea);

        DoubleClick(window);

        Assert.Equal(WindowState.Normal, window.WindowState);
        window.Close();
    }

    [AvaloniaFact]
    public void MainWindowTitleBar_IsADragArea()
    {
        using var app = new AppHarness();
        var root = app.ShowWindow().GetVisualDescendants().OfType<CaptionBar>().Single()
            .GetVisualDescendants().OfType<Border>().Single(b => b.Name == "Root");

        Assert.True(WindowDrag.GetIsDragArea(root));
    }

    [AvaloniaTheory]
    [InlineData("export")]
    [InlineData("choice")]
    [InlineData("preset")]
    public void DialogsCanBeDraggedByTheirWholeTopStrip_NotJustTheTitleText(string kind)
    {
        Window dialog = kind switch
        {
            "export" => new ExportDialogWindow(),
            "choice" => new ChoiceDialogWindow(new ChoiceRequest("Title", "Message", ["OK"], 0)),
            _ => new PresetNameDialogWindow("Name"),
        };
        dialog.Show();
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(); // hit testing looks at what was last rendered
        Dispatcher.UIThread.RunJobs();
        var strip = dialog.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "TitleBar");
        var bottom = strip.TranslatePoint(new Point(0, strip.Bounds.Height), dialog)!.Value.Y;
        var right = dialog.Bounds.Width;
        Assert.True(bottom >= 32, $"{bottom}"); // at least as tall as the main title bar

        // Just inside the 1 px frame, at every corner and in the middle.
        foreach (var x in new[] { 2, 24, right / 2, right - 2 })
        {
            foreach (var y in new[] { 2, bottom / 2, bottom - 1 })
            {
                Assert.True(Drags(new Point(x, y)), $"{x}, {y}");
            }
        }

        Assert.False(Drags(new Point(right / 2, bottom + 2)));
        dialog.Close();

        bool Drags(Point point)
            => ((Visual?)dialog.InputHitTest(point))?.GetSelfAndVisualAncestors().OfType<Control>().Any(WindowDrag.GetIsDragArea) == true;
    }

    private static Window Show(bool canResize, bool isDragArea)
    {
        var area = new Border { Background = Brushes.Gray, Height = 32 };
        WindowDrag.SetIsDragArea(area, true);
        WindowDrag.SetIsDragArea(area, isDragArea); // off means turned off again
        var window = new Window { Width = 300, Height = 200, CanResize = canResize, Content = new StackPanel { Children = { area } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static void DoubleClick(Window window)
    {
        var point = new Point(100, 16);
        for (var i = 0; i < 2; i++)
        {
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
        }

        Dispatcher.UIThread.RunJobs();
    }
}
