using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.UI.ViewModels;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Headless;

/// <summary>The virtualized thumbnail grid on a folder of thousands of images (Slice 16, decision 30a).</summary>
public class LargeFolderGridTests
{
    private const int Images = 2000;

    private static ScrollViewer Scroller(Window window)
        => window.GetVisualDescendants().OfType<ThumbnailGridView>().Single()
            .GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == "Scroller");

    private static Border[] Cells(Window window)
        => window.GetVisualDescendants().OfType<ThumbnailGridView>().Single()
            .GetVisualDescendants().OfType<Border>().Where(b => b.Classes.Contains("thumbnail")).ToArray();

    private static Border? Cell(Window window, int index)
        => Cells(window).SingleOrDefault(b => b.DataContext is ThumbnailItemViewModel item && item.Index == index);

    private static async Task<(AppHarness App, Window Window)> OpenAsync()
    {
        var app = new AppHarness();
        var window = app.ShowWindow();
        await app.LoadFolderAsync(Images);
        Dispatcher.UIThread.RunJobs();
        return (app, window);
    }

    private static void ScrollTo(ScrollViewer scroller, double across, bool vertical = true)
    {
        scroller.Offset = vertical ? new Vector(0, across) : new Vector(across, 0);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public async Task OnlyOnScreenRows_HaveControls()
    {
        var (app, window) = await OpenAsync();
        using var _ = app;

        var cells = Cells(window);

        Assert.InRange(cells.Length, 1, 200); // not 2,000
        Assert.True(app.Grid.ItemsPerRow > 1);
        Assert.Equal(0, app.Grid.VisibleRange.First);
        // Everything reported as visible has a control (the panel may realize a row or two more).
        var (first, last) = app.Grid.VisibleRange;
        Assert.All(Enumerable.Range(first, last - first + 1), i => Assert.NotNull(Cell(window, i)));
    }

    [AvaloniaFact]
    public async Task TheCellSize_MatchesTheConstantsTheVisibleRangeIsWorkedOutFrom()
    {
        var (app, window) = await OpenAsync();
        using var _ = app;
        var perRow = app.Grid.ItemsPerRow;

        var origin = Cell(window, 0)!.TranslatePoint(default, window)!.Value;
        var right = Cell(window, 1)!.TranslatePoint(default, window)!.Value;
        var below = Cell(window, perRow)!.TranslatePoint(default, window)!.Value;

        Assert.Equal(ThumbnailGridViewModel.CellWidth, right.X - origin.X, 0.5);
        Assert.Equal(ThumbnailGridViewModel.CellHeight, below.Y - origin.Y, 0.5);
        var scroller = Scroller(window);
        Assert.Equal(
            (int)(scroller.Viewport.Width / ThumbnailGridViewModel.CellWidth),
            perRow);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TheVisibleArea_Ends8pxInsideTheGrid_AndAtRestTheFirstCellIsWhereItWas(bool vertical)
    {
        var app = new AppHarness();
        using var _ = app;
        if (!vertical)
        {
            app.Layout.Toggle();
        }

        var window = app.ShowWindow();
        await app.LoadFolderAsync(Images);
        Dispatcher.UIThread.RunJobs();
        var grid = window.GetVisualDescendants().OfType<ThumbnailGridView>().Single();
        var presenter = Scroller(window).GetVisualDescendants().OfType<ScrollContentPresenter>().First();

        // A cut-off cell is clipped by the presenter, so it stops 8 px short of every edge of the grid.
        Assert.Equal(new Point(8, 8), presenter.TranslatePoint(default, grid)!.Value);
        Assert.Equal(grid.Bounds.Width - 16, presenter.Bounds.Width, 0.5);
        Assert.Equal(grid.Bounds.Height - 16, presenter.Bounds.Height, 0.5);
        Assert.True(presenter.ClipToBounds);

        // Unscrolled, the first cell's outline is where it was before: the 8 px gap plus its own 6 px margin.
        Assert.Equal(new Point(14, 14), Cell(window, 0)!.TranslatePoint(default, grid)!.Value);
    }

    [AvaloniaFact]
    public async Task Scrolling_MovesTheVisibleRange_AndRealizesThoseRows()
    {
        var (app, window) = await OpenAsync();
        using var _ = app;
        var perRow = app.Grid.ItemsPerRow;

        ScrollTo(Scroller(window), 50 * ThumbnailGridViewModel.CellHeight);

        Assert.Equal(50 * perRow, app.Grid.VisibleRange.First);
        Assert.NotNull(Cell(window, 50 * perRow));
        Assert.Null(Cell(window, 0));
    }

    [AvaloniaFact]
    public async Task ResizingTheWindow_Regroups_KeepingTheFirstVisibleImageOnScreen()
    {
        var (app, window) = await OpenAsync();
        using var _ = app;
        ScrollTo(Scroller(window), 60 * ThumbnailGridViewModel.CellHeight);
        var anchor = app.Grid.VisibleRange.First;
        var before = app.Grid.ItemsPerRow;

        window.Width -= 2 * ThumbnailGridViewModel.CellWidth;
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();

        Assert.NotEqual(before, app.Grid.ItemsPerRow);
        var (first, last) = app.Grid.VisibleRange;
        Assert.InRange(anchor, first, last);
        Assert.Equal(app.Grid.RowOf(anchor) * app.Grid.ItemsPerRow, first); // its row is the first one shown
        Assert.NotNull(Cell(window, anchor));
    }

    [AvaloniaFact]
    public async Task InTheHorizontalLayout_ColumnsScrollSideways()
    {
        var (app, window) = await OpenAsync();
        using var _ = app;

        app.Layout.SetOrientation(LayoutOrientation.Horizontal);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
        var perColumn = app.Grid.ItemsPerRow;
        var origin = Cell(window, 0)!.TranslatePoint(default, window)!.Value;
        var below = Cell(window, 1)!.TranslatePoint(default, window)!.Value;
        var right = Cell(window, perColumn)!.TranslatePoint(default, window)!.Value;

        Assert.Equal(ThumbnailGridViewModel.CellHeight, below.Y - origin.Y, 0.5);
        Assert.Equal(ThumbnailGridViewModel.CellWidth, right.X - origin.X, 0.5);

        ScrollTo(Scroller(window), 40 * ThumbnailGridViewModel.CellWidth, vertical: false);
        Assert.Equal(40 * perColumn, app.Grid.VisibleRange.First);
        Assert.NotNull(Cell(window, 40 * perColumn));
    }

    /// <summary>
    /// An indeterminate progress bar animates even while hidden, and brings a template of several visuals.
    /// A cell's progress bar exists only while its thumbnail loads (decision 30i), so loaded cells have none.
    /// </summary>
    [AvaloniaFact]
    public async Task OnceThumbnailsAreShown_TheirCellsHaveNoProgressBar()
    {
        var (app, window) = await OpenAsync();
        using var _ = app;
        var (first, last) = app.Grid.VisibleRange;
        await AppHarness.WaitUntilAsync(() => Enumerable.Range(first, last - first + 1).All(i => !app.Grid.Items[i].IsLoading));
        Dispatcher.UIThread.RunJobs();

        var loaded = Cells(window).Where(c => c.DataContext is ThumbnailItemViewModel { IsLoading: false }).ToArray();

        Assert.NotEmpty(loaded);
        Assert.All(loaded, c => Assert.Empty(c.GetVisualDescendants().OfType<ProgressBar>()));
    }

    [AvaloniaFact]
    public void TheLoadingIndicator_CreatesItsProgressBarOnlyWhileActive()
    {
        var indicator = new LoadingIndicator();
        Assert.Null(indicator.Child);

        indicator.IsActive = true;
        var bar = Assert.IsType<ProgressBar>(indicator.Child);
        Assert.True(bar.IsIndeterminate);

        indicator.IsActive = false;
        Assert.Null(indicator.Child);
    }

    /// <summary>
    /// Rebuilding cells for every row that scrolled into view set off a collection about once a second.
    /// Rows reuse their cells and only give them new items (decision 30i).
    /// </summary>
    [AvaloniaFact]
    public async Task Scrolling_ReusesTheCells_GivingThemTheNewImages()
    {
        var (app, window) = await OpenAsync();
        using var _ = app;
        var perRow = app.Grid.ItemsPerRow;
        var before = Cells(window).ToHashSet();

        ScrollTo(Scroller(window), 300 * ThumbnailGridViewModel.CellHeight);

        var after = Cells(window);
        Assert.NotEmpty(after);
        Assert.All(after, c => Assert.Contains(c, before));
        Assert.NotNull(Cell(window, 300 * perRow));
        Assert.Equal(app.Grid.Items[300 * perRow], Cell(window, 300 * perRow)!.DataContext);
    }

    [AvaloniaFact]
    public void ARowPanel_AddsAndRemovesCells_OnlyWhenTheCountChanges()
    {
        var panel = new ThumbnailRowPanel { ItemTemplate = new FuncDataTemplate<object>((_, _) => new Border()) };

        panel.Items = ["a", "b", "c"];
        var cells = panel.Children.ToArray();
        panel.Items = ["d", "e"];

        Assert.Equal(2, panel.Children.Count);
        Assert.Same(cells[0], panel.Children[0]);
        Assert.Same(cells[1], panel.Children[1]);
        Assert.Equal(["d", "e"], panel.Children.Select(c => c.DataContext));

        panel.Items = ["f", "g", "h", "i"];
        Assert.Equal(4, panel.Children.Count);
        Assert.Same(cells[0], panel.Children[0]);
        Assert.Equal("i", panel.Children[3].DataContext);
    }

    [AvaloniaFact]
    public async Task ReturningToTheGrid_ScrollsAFarImageIntoView()
    {
        var (app, window) = await OpenAsync();
        using var _ = app;

        app.Viewport.ShowSingle(1500);
        Dispatcher.UIThread.RunJobs();
        app.Viewport.ShowGrid();
        await AppHarness.WaitUntilAsync(() => Cell(window, 1500) is not null);
        Dispatcher.UIThread.RunJobs();

        var scroller = Scroller(window);
        var cell = Cell(window, 1500)!;
        // Measured from the visible area, which is inset 8 px inside the scroller.
        var visible = scroller.GetVisualDescendants().OfType<ScrollContentPresenter>().First();
        var top = cell.TranslatePoint(default, visible)!.Value.Y;
        Assert.InRange(top, -0.5, scroller.Viewport.Height - cell.Bounds.Height + 0.5);
        Assert.InRange(1500, app.Grid.VisibleRange.First, app.Grid.VisibleRange.Last);
    }
}
