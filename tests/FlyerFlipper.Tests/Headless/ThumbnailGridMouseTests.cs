using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Headless;

public class ThumbnailGridMouseTests
{
    private static Point CenterOfThumbnail(Window window, int index)
    {
        // The cell whose item has this index, however the grid nests its rows.
        var grid = window.GetVisualDescendants().OfType<ThumbnailGridView>().Single();
        var cell = grid.GetVisualDescendants().OfType<Border>()
            .Single(b => b.Classes.Contains("thumbnail") && b.DataContext is UI.ViewModels.ThumbnailItemViewModel { Index: var i } && i == index);
        return cell.TranslatePoint(new Point(cell.Bounds.Width / 2, cell.Bounds.Height / 2), window)!.Value;
    }

    private static void Click(Window window, Point point)
    {
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public async Task SingleClick_SelectsThumbnail_WithoutLeavingGrid()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        await app.LoadFolderAsync(4);

        Click(window, CenterOfThumbnail(window, 2));

        Assert.Equal(ViewportMode.Grid, app.Viewport.Mode);
        Assert.Equal(2, app.Viewport.CurrentIndex);
        Assert.Equal([false, false, true, false], app.Grid.Items.Select(i => i.IsCurrent));
    }

    [AvaloniaFact]
    public async Task SelectThenToggleViewportMode_OpensSelectedImage()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        await app.LoadFolderAsync(4);

        Click(window, CenterOfThumbnail(window, 3));
        window.KeyPressQwerty(PhysicalKey.V, RawInputModifiers.Control | RawInputModifiers.Shift);
        window.KeyReleaseQwerty(PhysicalKey.V, RawInputModifiers.Control | RawInputModifiers.Shift);
        await AppHarness.WaitUntilAsync(() => app.Single.Image is not null);

        Assert.Equal(ViewportMode.Single, app.Viewport.Mode);
        Assert.Equal("image03.png", app.Single.DisplayName);
    }

    [AvaloniaFact]
    public async Task Hover_TintsTheCell_WithoutAnOutline_SoItNeverLooksSelected()
    {
        // User, 2026-12-26: a grey hover outline read as a "ghost" second selection; hover is now a tint only.
        using var app = new AppHarness();
        var window = app.ShowWindow();
        await app.LoadFolderAsync(4);
        app.Viewport.Select(0);
        Dispatcher.UIThread.RunJobs();

        window.MouseMove(CenterOfThumbnail(window, 2));
        Dispatcher.UIThread.RunJobs();

        var cells = window.GetVisualDescendants().OfType<Border>().Where(b => b.Classes.Contains("thumbnail"))
            .ToDictionary(b => ((UI.ViewModels.ThumbnailItemViewModel)b.DataContext!).Index);
        static byte Alpha(Avalonia.Media.IBrush? brush) => brush is Avalonia.Media.ISolidColorBrush s ? s.Color.A : (byte)0;

        Assert.True(cells[2].IsPointerOver);
        Assert.True(Alpha(cells[2].Background) > 0, "the hovered cell is tinted");
        Assert.Equal(0, Alpha(cells[2].BorderBrush)); // no outline
        Assert.Equal(0, Alpha(cells[1].Background)); // others untinted
        Assert.True(Alpha(cells[0].BorderBrush) > 0, "the selected cell keeps its outline");
    }

    [AvaloniaFact]
    public async Task DoubleClick_OpensThumbnailInSingleView()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        await app.LoadFolderAsync(4);
        var point = CenterOfThumbnail(window, 1);

        Click(window, point);
        Click(window, point);

        Assert.Equal(ViewportMode.Single, app.Viewport.Mode);
        Assert.Equal(1, app.Viewport.CurrentIndex);
    }
}
