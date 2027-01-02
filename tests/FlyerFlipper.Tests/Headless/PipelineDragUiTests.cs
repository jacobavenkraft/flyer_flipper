using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.Behaviors;

namespace FlyerFlipper.Tests.Headless;

/// <summary>Dragging a step to a new place in the list (Slice 18f), with real mouse input.</summary>
public class PipelineDragUiTests
{
    private static ListBox StepList(Window window)
        => window.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "StepList");

    private static Border DropMarker(Window window)
        => window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "DropMarker");

    private static ListBoxItem Row(Window window, string name)
        => StepList(window).GetVisualDescendants().OfType<ListBoxItem>()
            .Single(r => r.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == name && t.IsVisible));

    private static string[] RowNames(AppHarness app) => [.. app.PipelineList.Items.Select(i => i.Name)];

    /// <summary>A point on row <paramref name="name"/>'s name, <paramref name="dy"/> px below its middle.</summary>
    private static Point On(Window window, string name, double dy = 0)
    {
        var row = Row(window, name);
        return row.TranslatePoint(new Point(row.Bounds.Width * 0.6, (row.Bounds.Height / 2) + dy), window)!.Value;
    }

    private static void Press(Window window, Point at)
    {
        window.MouseDown(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void MoveTo(Window window, Point to)
    {
        window.MouseMove(to, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Release(Window window, Point at)
    {
        window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Presses on <paramref name="from"/> and moves in a few steps to <paramref name="to"/>, button held.</summary>
    private static void DragTo(Window window, Point from, Point to)
    {
        Press(window, from);
        for (var i = 1; i <= 4; i++)
        {
            MoveTo(window, new Point(from.X + ((to.X - from.X) * i / 4), from.Y + ((to.Y - from.Y) * i / 4)));
        }
    }

    [AvaloniaFact]
    public void DraggingARowDown_ShowsWhereItWillLand_AndMovesItOnDrop_ReprocessingOnce()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.StepOf(ProcessorTypeIds.Invert).IsEnabled = true;
        app.StepOf(ProcessorTypeIds.Flip).IsEnabled = true;
        var reprocessed = 0;
        app.Steps.OutputChanged += (_, _) => reprocessed++;

        DragTo(window, On(window, "Invert"), On(window, "Flip", dy: 6)); // the lower half of Flip: below it

        Assert.True(ListReorder.IsDragging(StepList(window)));
        Assert.Equal(0.5, Row(window, "Invert").Opacity);
        Assert.True(DropMarker(window).IsVisible);
        Assert.Equal(4, ListReorder.DropGap(StepList(window))); // between Flip and Rotate
        var flip = Row(window, "Flip");
        var markerMiddle = DropMarker(window).TranslatePoint(new Point(0, 1), window)!.Value.Y;
        Assert.InRange(markerMiddle, flip.TranslatePoint(new Point(0, flip.Bounds.Height), window)!.Value.Y - 3, flip.TranslatePoint(new Point(0, flip.Bounds.Height), window)!.Value.Y + 3);
        Assert.Equal(0, reprocessed); // nothing changes until the drop
        Assert.Equal("Invert", RowNames(app)[1]);

        Release(window, On(window, "Flip", dy: 6));

        Assert.Equal(["Channels", "Grayscale", "Flip", "Invert", "Rotate", "Warp", "Resize"], RowNames(app));
        Assert.Equal("Invert", app.PipelineList.SelectedName);
        Assert.Equal(1, reprocessed);
        Assert.False(DropMarker(window).IsVisible);
        Assert.False(ListReorder.IsDragging(StepList(window)));
        Assert.All(StepList(window).GetVisualDescendants().OfType<ListBoxItem>(), r => Assert.Equal(1, r.Opacity));
    }

    [AvaloniaFact]
    public void DraggingTheLastRowAboveTheFirst_PutsItAtTheTop()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();

        DragTo(window, On(window, "Resize"), On(window, "Channels", dy: -6));
        Assert.Equal(0, ListReorder.DropGap(StepList(window)));
        Release(window, On(window, "Channels", dy: -6));

        Assert.Equal(["Resize", "Channels", "Invert", "Grayscale", "Flip", "Rotate", "Warp"], RowNames(app));
        Assert.Equal("Resize", app.PipelineList.SelectedName);
    }

    [AvaloniaFact]
    public void ASmallMovement_IsAClick_NotADrag()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var at = On(window, "Warp");

        Press(window, at);
        MoveTo(window, new Point(at.X + 2, at.Y + 2)); // under the threshold
        Assert.False(ListReorder.IsDragging(StepList(window)));
        Release(window, new Point(at.X + 2, at.Y + 2));

        Assert.Equal("Warp", app.PipelineList.SelectedName);
        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Rotate", "Warp", "Resize"], RowNames(app));
    }

    [AvaloniaFact]
    public void Escape_CancelsADrag_LeavingTheListAsItWas()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        DragTo(window, On(window, "Grayscale"), On(window, "Warp", dy: 6));
        Assert.True(ListReorder.IsDragging(StepList(window)));

        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.False(ListReorder.IsDragging(StepList(window)));
        Assert.False(DropMarker(window).IsVisible);
        Assert.Equal(1, Row(window, "Grayscale").Opacity);

        MoveTo(window, On(window, "Resize")); // the button is still down, but the drag is over
        Release(window, On(window, "Resize"));

        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Rotate", "Warp", "Resize"], RowNames(app));
    }

    [AvaloniaFact]
    public void LettingGoOutsideTheList_CancelsTheDrop()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var list = StepList(window);
        var outside = list.TranslatePoint(new Point(list.Bounds.Width + 40, list.Bounds.Height / 2), window)!.Value;

        DragTo(window, On(window, "Flip"), outside);
        Assert.True(ListReorder.IsDragging(StepList(window)));
        Assert.False(DropMarker(window).IsVisible); // nowhere to land
        Release(window, outside);

        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Rotate", "Warp", "Resize"], RowNames(app));
        Assert.False(ListReorder.IsDragging(StepList(window)));
    }

    [AvaloniaFact]
    public void DroppingARowOnItsOwnPlace_ChangesNothing_AndShowsNoLine()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var changes = 0;
        app.Steps.StepsChanged += (_, _) => changes++;

        DragTo(window, On(window, "Rotate", dy: -4), On(window, "Rotate", dy: 6));
        Assert.True(ListReorder.IsDragging(StepList(window)));
        Assert.False(DropMarker(window).IsVisible);
        Release(window, On(window, "Rotate", dy: 6));

        Assert.Equal(0, changes);
    }

    [AvaloniaFact]
    public void PressingOnTheCheckbox_NeverStartsADrag()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var box = Row(window, "Flip").GetVisualDescendants().OfType<CheckBox>().Single();
        var at = box.TranslatePoint(new Point(box.Bounds.Width / 2, box.Bounds.Height / 2), window)!.Value;

        DragTo(window, at, On(window, "Resize"));

        Assert.False(ListReorder.IsDragging(StepList(window)));
        Release(window, On(window, "Resize"));
        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Rotate", "Warp", "Resize"], RowNames(app));
    }

    private static readonly string[] DefaultOrder = ["Channels", "Invert", "Grayscale", "Flip", "Rotate", "Warp", "Resize"];

    private static void AssertNoDragShows(Window window)
    {
        Assert.False(DropMarker(window).IsVisible);
        Assert.All(StepList(window).GetVisualDescendants().OfType<ListBoxItem>(), r => Assert.Equal(1, r.Opacity));
    }

    [AvaloniaFact]
    public void DroppingBelowTheLastRow_PutsItAtTheBottom_AndTheListsKeysMoveItOn()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();

        DragTo(window, On(window, "Channels"), On(window, "Resize", dy: 6));
        Assert.True(DropMarker(window).IsVisible);
        Release(window, On(window, "Resize", dy: 6));
        Assert.Equal(["Invert", "Grayscale", "Flip", "Rotate", "Warp", "Resize", "Channels"], RowNames(app));

        window.KeyPressQwerty(PhysicalKey.ArrowUp, RawInputModifiers.Control); // the dropped row has the focus
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(["Invert", "Grayscale", "Flip", "Rotate", "Warp", "Channels", "Resize"], RowNames(app));
    }

    [AvaloniaFact]
    public void TheRightButton_NeverDrags()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();

        window.MouseDown(On(window, "Invert"), MouseButton.Right);
        window.MouseMove(On(window, "Warp", dy: 6), RawInputModifiers.RightMouseButton);
        Dispatcher.UIThread.RunJobs();
        AssertNoDragShows(window);
        window.MouseUp(On(window, "Warp", dy: 6), MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(DefaultOrder, RowNames(app));
    }

    [AvaloniaFact]
    public void LosingThePointerDuringADrag_CancelsIt_AndTheNextDragWorks()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        IPointer? pointer = null;
        window.AddHandler(InputElement.PointerMovedEvent, (_, e) => pointer = e.Pointer, handledEventsToo: true);

        DragTo(window, On(window, "Invert"), On(window, "Warp", dy: 6));
        Assert.True(DropMarker(window).IsVisible);
        pointer!.Capture(null);
        Dispatcher.UIThread.RunJobs();
        AssertNoDragShows(window);
        Release(window, On(window, "Warp", dy: 6));
        Assert.Equal(DefaultOrder, RowNames(app));

        // Another row: a second press in the same place would be a double-click, which renames.
        DragTo(window, On(window, "Flip"), On(window, "Channels", dy: -6));
        Release(window, On(window, "Channels", dy: -6));
        Assert.Equal(["Flip", "Channels", "Invert", "Grayscale", "Rotate", "Warp", "Resize"], RowNames(app));
    }

    [AvaloniaFact]
    public void DraggingInTheRenameBox_SelectsText_NotTheRow()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Invert"));
        Dispatcher.UIThread.RunJobs();
        app.PipelineList.RenameSelectedCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var box = StepList(window).GetVisualDescendants().OfType<TextBox>().Single(b => b.IsEffectivelyVisible);
        var at = box.TranslatePoint(new Point(10, box.Bounds.Height / 2), window)!.Value;

        DragTo(window, at, On(window, "Warp", dy: 6));
        AssertNoDragShows(window);
        Release(window, On(window, "Warp", dy: 6));

        Assert.True(app.PipelineList.IsRenaming);
        Assert.Equal(DefaultOrder, RowNames(app));
    }

    [AvaloniaFact]
    public void RemovingTheRowDuringItsDrag_CancelsTheDrop_SoNoOtherRowMoves()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        DragTo(window, On(window, "Invert"), On(window, "Warp", dy: 6));
        window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Release(window, On(window, "Warp", dy: 6));

        AssertNoDragShows(window);
        Assert.Equal(["Channels", "Grayscale", "Flip", "Rotate", "Warp", "Resize"], RowNames(app));
    }
}
