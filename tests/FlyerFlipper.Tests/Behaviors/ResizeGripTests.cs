using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Tests.Headless;
using FlyerFlipper.UI.Behaviors;

namespace FlyerFlipper.Tests.Behaviors;

/// <summary>The resize itself is the OS's and does nothing headlessly, so it needs a manual check.</summary>
public class ResizeGripTests
{
    /// <summary>At each edge and corner of the main window, the control under the pointer is the grip for it.</summary>
    [AvaloniaTheory]
    [InlineData(0, 0, WindowEdge.NorthWest, StandardCursorType.TopLeftCorner)]
    [InlineData(0.5, 0, WindowEdge.North, StandardCursorType.TopSide)]
    [InlineData(1, 0, WindowEdge.NorthEast, StandardCursorType.TopRightCorner)]
    [InlineData(0, 0.5, WindowEdge.West, StandardCursorType.LeftSide)]
    [InlineData(1, 0.5, WindowEdge.East, StandardCursorType.RightSide)]
    [InlineData(0, 1, WindowEdge.SouthWest, StandardCursorType.BottomLeftCorner)]
    [InlineData(0.5, 1, WindowEdge.South, StandardCursorType.BottomSide)]
    [InlineData(1, 1, WindowEdge.SouthEast, StandardCursorType.BottomRightCorner)]
    public void TheMainWindowsGrips_SitOnTheirOwnEdge_WithTheMatchingCursor(double x, double y, WindowEdge edge, StandardCursorType cursor)
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(); // hit testing looks at what was last rendered
        Dispatcher.UIThread.RunJobs();

        // 2 px inside the window: the grips are 5 px thick.
        var point = new Point(2 + (x * (window.Bounds.Width - 4)), 2 + (y * (window.Bounds.Height - 4)));
        var grip = Assert.IsAssignableFrom<Control>(window.InputHitTest(point));

        Assert.Equal(edge, ResizeGrip.GetEdge(grip));
        Assert.Equal(new Cursor(cursor).ToString(), grip.Cursor?.ToString());
    }

    [AvaloniaFact]
    public void TheMainWindowsGrips_ShowOnlyWhileItCanBeResized()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var grips = window.GetVisualDescendants().OfType<Grid>().Single(g => g.Name == "ResizeGrips");
        Assert.True(grips.IsVisible);

        window.CanResize = false;
        Assert.False(grips.IsVisible);

        window.CanResize = true;
        Assert.True(grips.IsVisible);

        window.WindowState = WindowState.FullScreen;
        Assert.False(grips.IsVisible);
    }

    [AvaloniaFact]
    public void WithoutAnEdge_TheCursorGoesToo()
    {
        var grip = new Border();
        ResizeGrip.SetEdge(grip, WindowEdge.East);
        Assert.NotNull(grip.Cursor);

        ResizeGrip.SetEdge(grip, null);

        Assert.Null(grip.Cursor);
    }
}
