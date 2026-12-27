using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.UI.ViewModels;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Headless;

/// <summary>The splitter between the controls and the images (decision 31).</summary>
public class SplitLayoutTests
{
    private const double Gap = SplitLayout.SplitterThickness;

    private static Window Show(SplitLayout layout, double width = 800, double height = 600)
    {
        var window = new Window { Width = width, Height = height, Content = layout };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static SplitLayout Vertical(double naturalHeight = 120)
        => new() { Pane = new Border { Child = new Border { Height = naturalHeight } }, Content = new Border() };

    private static void Drag(SplitLayout layout, double by)
    {
        var vector = layout.Orientation == Orientation.Vertical ? new Vector(0, by) : new Vector(by, 0);
        layout.Splitter.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragStartedEvent });
        layout.Splitter.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = vector });
        layout.Splitter.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragCompletedEvent, Vector = vector });
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void WhileDragging_ThePaneFollows_ButThePaneExtentIsOnlySet_WhenTheDragEnds()
    {
        var layout = Vertical();
        Show(layout);
        var changes = 0;
        layout.PropertyChanged += (_, e) => changes += e.Property == SplitLayout.PaneExtentProperty ? 1 : 0;

        layout.Splitter.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragStartedEvent });
        for (var i = 0; i < 5; i++)
        {
            layout.Splitter.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragDeltaEvent, Vector = new Vector(0, 10) });
            Dispatcher.UIThread.RunJobs();
        }

        Assert.Equal(170, layout.Pane!.Bounds.Height, 0.5);
        Assert.True(double.IsNaN(layout.PaneExtent));
        Assert.Equal(0, changes);

        layout.Splitter.RaiseEvent(new VectorEventArgs { RoutedEvent = Thumb.DragCompletedEvent });
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(170, layout.PaneExtent, 0.5);
        Assert.Equal(1, changes);
        Assert.Equal(170, layout.Pane.Bounds.Height, 0.5);
    }

    [AvaloniaFact]
    public void Vertical_ThePaneTakesItsNaturalHeight_TheSplitterSitsBelowIt_AndTheContentTakesTheRest()
    {
        var layout = Vertical();
        Show(layout);

        Assert.Equal(new Rect(0, 0, 800, 120), layout.Pane!.Bounds);
        Assert.Equal(new Rect(0, 120, 800, Gap), layout.Splitter.Bounds);
        Assert.Equal(new Rect(0, 120 + Gap, 800, 600 - 120 - Gap), layout.Content!.Bounds);
    }

    [AvaloniaFact]
    public void Dragging_ResizesThePane_NeverBelowItsMinimum_AndLeavingTheContentItsShare()
    {
        var layout = Vertical();
        Show(layout);

        Drag(layout, 100);
        Assert.Equal(220, layout.PaneExtent);
        Assert.Equal(220, layout.Pane!.Bounds.Height);

        Drag(layout, 1000);
        Assert.Equal(600 - Gap - layout.ContentMinimum, layout.Pane.Bounds.Height);

        // Back to the minimum: NaN again, so the pane follows its content.
        Drag(layout, -1000);
        Assert.True(double.IsNaN(layout.PaneExtent));
        Assert.Equal(120, layout.Pane.Bounds.Height);
    }

    [AvaloniaFact]
    public void AtItsMinimum_ThePaneFollowsItsContent()
    {
        var layout = Vertical();
        Show(layout);

        ((Border)((Border)layout.Pane!).Child!).Height = 180;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(180, layout.Pane.Bounds.Height);
    }

    [AvaloniaFact]
    public void Horizontal_ThePaneIsNeverNarrowerThanItsMinimum_HoweverWideItsContent()
    {
        var layout = new SplitLayout
        {
            Orientation = Orientation.Horizontal,
            PaneMinimum = 300,
            Pane = new TextBlock { Text = new string('x', 500) },
            Content = new Border(),
        };
        Show(layout);
        Assert.Equal(new Rect(0, 0, 300, 600), layout.Pane!.Bounds);
        Assert.Equal(new Rect(300, 0, Gap, 600), layout.Splitter.Bounds);

        layout.PaneExtent = 200;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(300, layout.Pane.Bounds.Width);

        Drag(layout, 150);
        Assert.Equal(450, layout.Pane.Bounds.Width);
        Assert.Equal(new Rect(450 + Gap, 0, 800 - 450 - Gap, 600), layout.Content!.Bounds);
    }

    [AvaloniaFact]
    public void AShrinkingWindow_TakesSpaceFromAWidenedPane_DownToItsMinimum()
    {
        var layout = Vertical();
        layout.PaneExtent = 400;
        var window = Show(layout);
        Assert.Equal(400, layout.Pane!.Bounds.Height);

        window.Height = 450;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(450 - Gap - layout.ContentMinimum, layout.Pane.Bounds.Height);

        window.Height = 200;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(120, layout.Pane.Bounds.Height);
        Assert.Equal(400, layout.PaneExtent); // remembered for when the window grows again
    }

    [AvaloniaFact]
    public void TheSplitterCursor_PointsAlongTheSplit()
    {
        var layout = Vertical();
        Show(layout);
        var vertical = layout.Splitter.Cursor;

        layout.Orientation = Orientation.Horizontal;

        Assert.NotNull(vertical);
        Assert.NotSame(vertical, layout.Splitter.Cursor);
    }

    private static SplitLayout Workspace(Window window)
        => window.GetVisualDescendants().OfType<SplitLayout>().Single(s => s.Name == "Workspace");

    private static TextBox FolderBox(Window window)
        => window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "FolderPathInput");

    [AvaloniaFact]
    public void InTheMainWindow_WideningTheSidePanel_StretchesTheFolderBoxSideways()
    {
        using var app = new AppHarness();
        app.Layout.SetOrientation(LayoutOrientation.Horizontal);
        var window = app.ShowWindow();
        var workspace = Workspace(window);
        var before = FolderBox(window).Bounds;
        Assert.Equal(MainWindowViewModel.HorizontalControlsMinimumWidth, workspace.Pane!.Bounds.Width);

        Drag(workspace, 200);

        var after = FolderBox(window).Bounds;
        Assert.Equal(MainWindowViewModel.HorizontalControlsMinimumWidth + 200, workspace.Pane.Bounds.Width);
        Assert.Equal(before.Width + 200, after.Width, 0.5);
        Assert.Equal(before.Height, after.Height);
        Assert.Equal(MainWindowViewModel.HorizontalControlsMinimumWidth + 200, app.MainViewModel.ControlsExtent);
    }

    [AvaloniaFact]
    public void InTheMainWindow_MakingTheControlsTaller_LeavesTheirInputsTheirOwnHeight()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var workspace = Workspace(window);
        var paneBefore = workspace.Pane!.Bounds.Height;
        var boxBefore = FolderBox(window).Bounds;

        Drag(workspace, 40);

        Assert.Equal(paneBefore + 40, workspace.Pane.Bounds.Height);
        Assert.Equal(boxBefore, FolderBox(window).Bounds);
    }

    [AvaloniaFact]
    public void TheDraggedSize_IsKeptForEachOrientation()
    {
        using var app = new AppHarness();
        var viewModel = app.MainViewModel;
        Assert.True(double.IsNaN(viewModel.ControlsMinimum));

        viewModel.ControlsExtent = 250;
        app.Layout.Toggle();
        Assert.Equal(Orientation.Horizontal, viewModel.ControlsOrientation);
        Assert.Equal(MainWindowViewModel.HorizontalControlsMinimumWidth, viewModel.ControlsMinimum);
        Assert.True(double.IsNaN(viewModel.ControlsExtent));

        viewModel.ControlsExtent = 420;
        app.Layout.Toggle();
        Assert.Equal(Orientation.Vertical, viewModel.ControlsOrientation);
        Assert.Equal(250, viewModel.ControlsExtent);

        app.Layout.Toggle();
        Assert.Equal(420, viewModel.ControlsExtent);

        // Both are held where the settings can save them (Slice 21).
        Assert.Equal((250d, 420d), (app.PanelSizes.Vertical, app.PanelSizes.Horizontal));
    }

    [AvaloniaFact]
    public void ARestoredSize_IsShown_ForTheCurrentOrientationOnly()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var workspace = Workspace(window);

        var natural = workspace.Pane!.Bounds.Height;

        app.PanelSizes.Set(LayoutOrientation.Horizontal, 500); // not the layout on screen
        Dispatcher.UIThread.RunJobs();
        Assert.True(double.IsNaN(app.MainViewModel.ControlsExtent));
        Assert.Equal(natural, workspace.Pane.Bounds.Height);

        app.PanelSizes.Set(LayoutOrientation.Vertical, natural + 30);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(natural + 30, app.MainViewModel.ControlsExtent);
        Assert.Equal(natural + 30, workspace.Pane.Bounds.Height);

        app.Layout.Toggle();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(500, workspace.Pane.Bounds.Width);
    }

    [AvaloniaFact]
    public void DraggingBackToTheMinimum_ForgetsTheSize()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var workspace = Workspace(window);

        Drag(workspace, 60);
        Assert.False(double.IsNaN(app.PanelSizes.Vertical));

        Drag(workspace, -500);
        Assert.True(double.IsNaN(app.PanelSizes.Vertical));
    }
}
