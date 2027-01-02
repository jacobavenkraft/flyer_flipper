using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.Tests.Headless;
using FlyerFlipper.UI.Behaviors;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.Tests.Behaviors;

/// <summary>Dragging rows in a plain list, with no line to show. <see cref="PipelineDragUiTests"/> covers it in the steps list.</summary>
public class ListReorderTests
{
    [AvaloniaFact]
    public void ADrop_RunsTheCommandOnce_WithWhereTheRowEndsUp()
    {
        var (window, list) = Show();
        var moves = new List<RowMove>();
        ListReorder.SetMoveCommand(list, new RelayCommand<RowMove>(m => moves.Add(m!)));

        Drag(window, list, 0, 2, below: true);
        Drag(window, list, 3, 1, below: false);

        Assert.Equal([new(0, 2), new(3, 1)], moves);
        window.Close();
    }

    [AvaloniaFact]
    public void WhileTheCommandCannotRun_OrOnceItIsRemoved_NothingDrags()
    {
        var (window, list) = Show();
        var (runs, allowed) = (0, false);
        ListReorder.SetMoveCommand(list, new RelayCommand<RowMove>(_ => runs++, _ => allowed));

        Drag(window, list, 0, 2, below: true, drags: false);
        Assert.Equal(0, runs);

        allowed = true;
        Drag(window, list, 0, 2, below: true);
        Assert.Equal(1, runs);

        ListReorder.SetMoveCommand(list, null);
        Drag(window, list, 0, 2, below: true, drags: false);
        Assert.Equal(1, runs);
        window.Close();
    }

    private static (Window Window, ListBox List) Show()
    {
        var list = new ListBox { ItemsSource = new[] { "One", "Two", "Three", "Four" } };
        var window = new Window { Width = 300, Height = 400, Content = list };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, list);
    }

    private static void Drag(Window window, ListBox list, int from, int to, bool below, bool drags = true)
    {
        var end = On(window, list, to, below ? 0.8 : 0.2);
        window.MouseDown(On(window, list, from, 0.5), MouseButton.Left);
        window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(drags, ListReorder.IsDragging(list));
        Assert.Equal(drags ? 0.5 : 1, list.ContainerFromIndex(from)!.Opacity);
        window.MouseUp(end, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.False(ListReorder.IsDragging(list));
        Assert.Equal(1, list.ContainerFromIndex(from)!.Opacity);
    }

    private static Point On(Window window, ListBox list, int index, double down)
    {
        var row = list.ContainerFromIndex(index)!;
        return row.TranslatePoint(new Point(50, row.Bounds.Height * down), window)!.Value;
    }
}
