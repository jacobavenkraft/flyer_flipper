using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Headless;

/// <summary>Decision 34: arrows, Page Up/Down, Home/End and Enter in the thumbnail grid, with real key presses.</summary>
public class ThumbnailGridKeyboardTests
{
    private static async Task<(AppHarness App, MainWindow Window)> GridAsync(int images, LayoutOrientation orientation = LayoutOrientation.Vertical)
    {
        var app = new AppHarness();
        app.Layout.SetOrientation(orientation);
        var window = app.ShowWindow();
        window.Width = 1200;
        window.Height = 900;
        Dispatcher.UIThread.RunJobs();
        await app.LoadFolderAsync(images);
        Dispatcher.UIThread.RunJobs();
        return (app, window);
    }

    private static void Press(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Select(AppHarness app, int index)
    {
        app.Viewport.Select(index);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public async Task Arrows_MoveTheWayTheyPoint_InTheVerticalLayout()
    {
        var (app, window) = await GridAsync(40);
        using var _ = app;
        var perRow = app.Grid.ItemsPerRow;
        Assert.True(perRow > 1, "the test needs several images per row");
        Select(app, 0);

        Press(window, PhysicalKey.ArrowRight);
        Assert.Equal(1, app.Viewport.CurrentIndex);
        Press(window, PhysicalKey.ArrowDown);
        Assert.Equal(1 + perRow, app.Viewport.CurrentIndex);
        Press(window, PhysicalKey.ArrowLeft);
        Assert.Equal(perRow, app.Viewport.CurrentIndex);
        Press(window, PhysicalKey.ArrowUp);
        Assert.Equal(0, app.Viewport.CurrentIndex);

        // At the start nothing further back exists: the selection stays put.
        Press(window, PhysicalKey.ArrowUp);
        Press(window, PhysicalKey.ArrowLeft);
        Assert.Equal(0, app.Viewport.CurrentIndex);
        Assert.Equal(ViewportMode.Grid, app.Viewport.Mode);
    }

    [AvaloniaFact]
    public async Task Arrows_MoveTheWayTheyPoint_InTheHorizontalLayout()
    {
        var (app, window) = await GridAsync(40, LayoutOrientation.Horizontal);
        using var _ = app;
        var perColumn = app.Grid.ItemsPerRow;
        Assert.True(perColumn > 1, "the test needs several images per column");
        Select(app, 0);

        Press(window, PhysicalKey.ArrowDown); // down the column
        Assert.Equal(1, app.Viewport.CurrentIndex);
        Press(window, PhysicalKey.ArrowRight); // to the next column
        Assert.Equal(1 + perColumn, app.Viewport.CurrentIndex);
        Press(window, PhysicalKey.ArrowUp);
        Assert.Equal(perColumn, app.Viewport.CurrentIndex);
        Press(window, PhysicalKey.ArrowLeft);
        Assert.Equal(0, app.Viewport.CurrentIndex);
    }

    [AvaloniaFact]
    public async Task MovingOnFromAColumnTheShortLastRowDoesNotReach_LandsOnTheLastImage()
    {
        var (app, window) = await GridAsync(40);
        using var _ = app;
        var perRow = app.Grid.ItemsPerRow;
        var count = app.Grid.Items.Count;
        var lastRowStart = app.Grid.RowOf(count - 1) * app.Grid.ItemsPerRow;
        Assert.True(count - lastRowStart < perRow, "the test needs a short last row");
        Select(app, lastRowStart - 1); // the end of the row above, past where the last row reaches

        Press(window, PhysicalKey.ArrowDown);
        Assert.Equal(count - 1, app.Viewport.CurrentIndex);

        Press(window, PhysicalKey.ArrowDown); // already on the last row
        Assert.Equal(count - 1, app.Viewport.CurrentIndex);
    }

    [AvaloniaFact]
    public async Task PageKeys_MoveAScreenfulOfRows_AndKeepTheSelectionInView()
    {
        var (app, window) = await GridAsync(200);
        using var _ = app;
        var page = app.Grid.RowsPerPage * app.Grid.ItemsPerRow;
        Select(app, 0);

        Press(window, PhysicalKey.PageDown);
        Press(window, PhysicalKey.PageDown);
        Assert.Equal(2 * page, app.Viewport.CurrentIndex);
        Dispatcher.UIThread.RunJobs();
        Assert.InRange(2 * page, app.Grid.VisibleRange.First, app.Grid.VisibleRange.Last); // scrolled to it

        Press(window, PhysicalKey.PageUp);
        Assert.Equal(page, app.Viewport.CurrentIndex);
    }

    [AvaloniaFact]
    public async Task PageKeys_StopAtTheEnds()
    {
        var (app, window) = await GridAsync(30);
        using var _ = app;
        Select(app, 2);

        Press(window, PhysicalKey.PageUp);
        Assert.Equal(0, app.Viewport.CurrentIndex);
        for (var i = 0; i < 5; i++)
        {
            Press(window, PhysicalKey.PageDown);
        }

        Assert.Equal(29, app.Viewport.CurrentIndex);
    }

    [AvaloniaFact]
    public async Task HomeAndEnd_GoToTheFirstAndLastImage()
    {
        var (app, window) = await GridAsync(120);
        using var _ = app;
        Select(app, 5);

        Press(window, PhysicalKey.End);
        Assert.Equal(119, app.Viewport.CurrentIndex);
        Dispatcher.UIThread.RunJobs();
        Assert.InRange(119, app.Grid.VisibleRange.First, app.Grid.VisibleRange.Last);

        Press(window, PhysicalKey.Home);
        Assert.Equal(0, app.Viewport.CurrentIndex);
    }

    [AvaloniaFact]
    public async Task Enter_OpensTheSelectedImage()
    {
        var (app, window) = await GridAsync(10);
        using var _ = app;
        Select(app, 3);

        Press(window, PhysicalKey.Enter);

        Assert.Equal(ViewportMode.Single, app.Viewport.Mode);
        Assert.Equal(3, app.Viewport.CurrentIndex);
    }

    [AvaloniaFact]
    public async Task Typing_InTheFolderBox_KeepsTheKeys_UntilTheGridIsClicked()
    {
        var (app, window) = await GridAsync(20);
        using var _ = app;
        Select(app, 4);
        var folderBox = window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "FolderPathInput");
        folderBox.Focus();
        Dispatcher.UIThread.RunJobs();

        Press(window, PhysicalKey.ArrowRight);
        Press(window, PhysicalKey.End);
        Assert.Equal(4, app.Viewport.CurrentIndex); // the text box had them

        var grid = window.GetVisualDescendants().OfType<ThumbnailGridView>().Single();
        var cell = grid.GetVisualDescendants().OfType<Border>()
            .Single(b => b.Classes.Contains("thumbnail") && b.DataContext is UI.ViewModels.ThumbnailItemViewModel { Index: 2 });
        var point = cell.TranslatePoint(new Point(cell.Bounds.Width / 2, cell.Bounds.Height / 2), window)!.Value;
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.False(folderBox.IsFocused);

        Press(window, PhysicalKey.ArrowRight);
        Assert.Equal(3, app.Viewport.CurrentIndex);
    }

    [AvaloniaFact]
    public async Task InSingleView_TheGridKeysDoNothing()
    {
        var (app, window) = await GridAsync(10);
        using var _ = app;
        app.Viewport.ShowSingle(3);
        Dispatcher.UIThread.RunJobs();

        Press(window, PhysicalKey.End);
        Press(window, PhysicalKey.PageDown);
        Press(window, PhysicalKey.ArrowDown);

        Assert.Equal((ViewportMode.Single, 3), (app.Viewport.Mode, app.Viewport.CurrentIndex));
    }
}
