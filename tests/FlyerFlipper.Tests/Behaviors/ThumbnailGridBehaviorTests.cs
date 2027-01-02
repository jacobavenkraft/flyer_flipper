using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Tests.Headless;
using FlyerFlipper.UI.Behaviors;
using FlyerFlipper.UI.ViewModels;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Behaviors;

/// <summary>
/// The grid's mouse wheel, and clicks that miss the thumbnails. Clicks on them are in <see cref="ThumbnailGridMouseTests"/>,
/// and scrolling to an image in <see cref="LargeFolderGridTests"/>.
/// </summary>
public class ThumbnailGridBehaviorTests
{
    [AvaloniaFact]
    public async Task InTheHorizontalLayout_TheWheelScrollsSideways_StoppingAtTheEnds()
    {
        using var app = new AppHarness();
        var (window, scroller) = await ShowAsync(app, 60, LayoutOrientation.Horizontal);
        var end = scroller.Extent.Width - scroller.Viewport.Width;
        Assert.True(end > 200);

        Wheel(window, scroller, new Vector(0, -1));
        Assert.Equal(new Vector(50, 0), scroller.Offset);
        Wheel(window, scroller, new Vector(0, -2));
        Assert.Equal(new Vector(150, 0), scroller.Offset);
        Wheel(window, scroller, new Vector(0, 1));
        Assert.Equal(new Vector(100, 0), scroller.Offset);

        Wheel(window, scroller, new Vector(0, 10));
        Assert.Equal(new Vector(0, 0), scroller.Offset);
        Wheel(window, scroller, new Vector(0, -1000));
        Assert.Equal(end, scroller.Offset.X, 0.5);
    }

    [AvaloniaFact]
    public async Task InTheVerticalLayout_TheWheelScrollsDown()
    {
        using var app = new AppHarness();
        var (window, scroller) = await ShowAsync(app, 60, LayoutOrientation.Vertical);

        Wheel(window, scroller, new Vector(0, -1));

        Assert.Equal(0, scroller.Offset.X);
        Assert.True(scroller.Offset.Y > 0);
    }

    [AvaloniaTheory]
    [InlineData("gap")]
    [InlineData("blank")]
    [InlineData("empty")]
    public async Task ClickingBesideTheThumbnails_FocusesTheGrid_AndKeepsTheSelection(string where)
    {
        using var app = new AppHarness();
        var (window, scroller) = await ShowAsync(app, where == "empty" ? 0 : 2, LayoutOrientation.Vertical);
        var grid = Grid(window);
        if (where != "empty")
        {
            app.Viewport.Select(1);
        }

        var selected = app.Viewport.CurrentIndex;
        FocusTheFolderBox(window);

        Click(window, grid, where switch
        {
            "gap" => new Point(8 + ThumbnailGridViewModel.CellWidth, 100), // between the first two cells
            "blank" => new Point(grid.Bounds.Width - 40, grid.Bounds.Height - 40),
            _ => new Point(grid.Bounds.Width / 2, grid.Bounds.Height / 2), // on the message
        });

        Assert.Same(grid, window.FocusManager!.GetFocusedElement());
        Assert.Equal(selected, app.Viewport.CurrentIndex);
    }

    [AvaloniaFact]
    public async Task UsingTheScrollBar_FocusesTheGrid_AndKeepsTheSelection()
    {
        using var app = new AppHarness();
        var (window, scroller) = await ShowAsync(app, 60, LayoutOrientation.Vertical);
        app.Viewport.Select(1);
        FocusTheFolderBox(window);
        var bar = scroller.GetVisualDescendants().OfType<ScrollBar>().Single(b => b.Orientation == Orientation.Vertical);

        Click(window, bar, new Point(bar.Bounds.Width / 2, bar.Bounds.Height * 0.8));

        Assert.True(scroller.Offset.Y > 0);
        Assert.Same(Grid(window), window.FocusManager!.GetFocusedElement());
        Assert.Equal(1, app.Viewport.CurrentIndex);
    }

    [AvaloniaFact]
    public async Task RightClickingAThumbnail_KeepsTheSelection()
    {
        using var app = new AppHarness();
        var (window, _) = await ShowAsync(app, 4, LayoutOrientation.Vertical);
        app.Viewport.Select(1);

        Click(window, Grid(window), new Point(80, 100), MouseButton.Right);

        Assert.Equal(1, app.Viewport.CurrentIndex);
    }

    /// <summary>A view model the grid no longer shows must not scroll it, or be told what is on screen.</summary>
    [AvaloniaFact]
    public async Task WithoutItsViewModel_TheGridIsLetGo()
    {
        using var app = new AppHarness();
        var (window, scroller) = await ShowAsync(app, 60, LayoutOrientation.Vertical);
        var range = app.Grid.VisibleRange;

        ThumbnailScroll.SetGrid(scroller, null);
        scroller.Offset = new Vector(0, 2 * ThumbnailGridViewModel.CellHeight);
        Tick();
        Assert.Equal(range, app.Grid.VisibleRange);
        app.Grid.MoveSelection(GridMove.First);
        Tick();
        Assert.Equal(2 * ThumbnailGridViewModel.CellHeight, scroller.Offset.Y);

        ThumbnailScroll.SetGrid(scroller, app.Grid);
        Assert.NotEqual(range, app.Grid.VisibleRange);
        app.Grid.MoveSelection(GridMove.First);
        Tick();
        Assert.InRange(scroller.Offset.Y, 0, 10);
    }

    private static async Task<(Window Window, ScrollViewer Scroller)> ShowAsync(AppHarness app, int images, LayoutOrientation orientation)
    {
        app.Layout.SetOrientation(orientation);
        var window = app.ShowWindow();
        if (images > 0)
        {
            await app.LoadFolderAsync(images);
        }

        Tick();
        return (window, Grid(window).GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == "Scroller"));
    }

    private static ThumbnailGridView Grid(Window window) => window.GetVisualDescendants().OfType<ThumbnailGridView>().Single();

    private static void FocusTheFolderBox(Window window)
        => Assert.True(window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "FolderPathInput").Focus());

    private static void Wheel(Window window, Visual target, Vector delta)
    {
        window.MouseWheel(target.TranslatePoint(new Point(100, 100), window)!.Value, delta);
        Tick();
    }

    private static void Click(Window window, Visual target, Point at, MouseButton button = MouseButton.Left)
    {
        var point = target.TranslatePoint(at, window)!.Value;
        window.MouseMove(point);
        window.MouseDown(point, button);
        window.MouseUp(point, button);
        Tick();
    }

    private static void Tick()
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }
}
