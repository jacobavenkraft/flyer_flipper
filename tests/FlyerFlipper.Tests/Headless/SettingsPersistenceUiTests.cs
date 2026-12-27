using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Settings;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.Infrastructure.Settings;
using FlyerFlipper.Tests.TestSupport;
using FlyerFlipper.UI.Settings;
using FlyerFlipper.UI.ViewModels;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Headless;

public class SettingsPersistenceUiTests
{
    // ---- Window placement ----------------------------------------------------------------------

    [AvaloniaFact]
    public void Tracker_AppliesSavedSizePositionAndMaximizedState()
    {
        using var app = new AppHarness();
        var window = new MainWindow(app.MainViewModel);
        var tracker = new WindowPlacementTracker();

        tracker.Attach(window, new WindowPlacement(120, 90, 1100, 750, IsMaximized: true));
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(WindowStartupLocation.Manual, window.WindowStartupLocation);
        Assert.Equal(new PixelPoint(120, 90), window.Position);
        Assert.Equal((1100d, 750d), (window.Width, window.Height));
        Assert.Equal(WindowState.Maximized, window.WindowState);
        Assert.Equal(new WindowPlacement(120, 90, 1100, 750, true), tracker.Current);
        window.Close();
    }

    [AvaloniaFact]
    public void Tracker_HidesTheWindowWhileRestoringPosition()
    {
        // A window manager that ignores the pre-show position shows the window in the wrong place first; hiding it
        // until the position has been re-applied is what keeps that from being a visible jump.
        using var app = new AppHarness();
        var window = new MainWindow(app.MainViewModel);

        new WindowPlacementTracker((_, _) => { }, hideWhileRestoring: true).Attach(window, new WindowPlacement(120, 90, 1100, 750, IsMaximized: false));

        Assert.Equal(0d, window.Opacity);
    }

    [AvaloniaFact]
    public void Tracker_HidesOnlyOffWindows_ByDefault()
    {
        // Windows honours the pre-show position, so hiding there only delayed the window (user's choice, 2026-12-19).
        using var app = new AppHarness();
        var window = new MainWindow(app.MainViewModel);

        new WindowPlacementTracker().Attach(window, new WindowPlacement(120, 90, 1100, 750, IsMaximized: false));

        Assert.Equal(OperatingSystem.IsWindows() ? 1d : 0d, window.Opacity);
    }

    [AvaloniaFact]
    public void Tracker_WithoutTheHide_StillRestoresThePosition_AndNeverHides()
    {
        using var app = new AppHarness();
        var window = new MainWindow(app.MainViewModel);
        var opacities = new List<double>();
        var tracker = new WindowPlacementTracker((_, action) => { opacities.Add(window.Opacity); action(); }, hideWhileRestoring: false);

        tracker.Attach(window, new WindowPlacement(120, 90, 1100, 750, IsMaximized: false));
        Assert.Equal(1d, window.Opacity);
        window.Show();

        Assert.All(opacities, o => Assert.Equal(1d, o));
        Assert.Equal(1d, window.Opacity);
        Assert.Equal(new PixelPoint(120, 90), window.Position);
        Assert.Equal(new WindowPlacement(120, 90, 1100, 750, false), tracker.Current);
        window.Close();
    }

    [AvaloniaFact]
    public void Tracker_NothingToRestore_LeavesTheWindowVisible()
    {
        using var app = new AppHarness();
        var window = new MainWindow(app.MainViewModel);

        new WindowPlacementTracker().Attach(window, null);

        Assert.Equal(1d, window.Opacity);
    }

    /// <summary>Runs scheduled restore steps immediately, so the restore completes without a real clock.</summary>
    private static readonly Action<TimeSpan, Action> RunImmediately = static (_, action) => action();

    [AvaloniaFact]
    public void Tracker_AlwaysRevealsTheWindowAfterRestoring()
    {
        // The window is hidden to restore it, so failing to reveal it would leave the app invisible.
        using var app = new AppHarness();
        var window = new MainWindow(app.MainViewModel);
        var tracker = new WindowPlacementTracker(RunImmediately);

        tracker.Attach(window, new WindowPlacement(120, 90, 1100, 750, IsMaximized: false));
        Assert.Equal(0d, window.Opacity);

        window.Show();

        Assert.Equal(1d, window.Opacity);
        Assert.Equal(new PixelPoint(120, 90), window.Position);
        Assert.Equal(new WindowPlacement(120, 90, 1100, 750, false), tracker.Current);
        window.Close();
    }

    [AvaloniaFact]
    public void Tracker_RevealsTheWindowEvenWhenThePositionNeverSticks()
    {
        // A window manager that refuses to honour the position must not leave the window hidden forever.
        using var app = new AppHarness();
        var window = new MainWindow(app.MainViewModel);
        var stubborn = new WindowPlacementTracker((_, action) =>
        {
            window.Position = new PixelPoint(7, 9); // whatever we ask for, the window sits here
            action();
        });

        stubborn.Attach(window, new WindowPlacement(120, 90, 1100, 750, IsMaximized: false));
        window.Show();

        Assert.Equal(1d, window.Opacity);
        window.Close();
    }

    [AvaloniaFact]
    public void Tracker_PlacementOffEveryScreen_IsCenteredInstead()
    {
        using var app = new AppHarness();
        var window = new MainWindow(app.MainViewModel);

        new WindowPlacementTracker().Attach(window, new WindowPlacement(-5000, 4000, 1100, 750, IsMaximized: false));

        Assert.Equal(WindowStartupLocation.CenterScreen, window.WindowStartupLocation);
        Assert.Equal((1100d, 750d), (window.Width, window.Height));
    }

    [AvaloniaFact]
    public void Tracker_ASavedSizeBiggerThanTheScreen_IsFittedToIt()
    {
        using var app = new AppHarness();
        var window = new MainWindow(app.MainViewModel);
        var screen = window.Screens!.Primary!;
        var area = screen.WorkingArea;
        var tracker = new WindowPlacementTracker((_, _) => { });

        // Saved on a much bigger display, with its top-left on this one.
        tracker.Attach(window, new WindowPlacement(area.X + 100, area.Y + 100, area.Width * 2, area.Height * 2, IsMaximized: false));

        Assert.Equal(WindowStartupLocation.Manual, window.WindowStartupLocation);
        Assert.Equal(area.Width / screen.Scaling, window.Width, 3);
        Assert.Equal(area.Height / screen.Scaling, window.Height, 3);
        Assert.Equal(new PixelPoint(area.X, area.Y), window.Position);
    }

    [AvaloniaFact]
    public void Tracker_TinySavedSize_IsRaisedToMinimum()
    {
        using var app = new AppHarness();
        var window = new MainWindow(app.MainViewModel);

        new WindowPlacementTracker().Attach(window, new WindowPlacement(100, 100, 50, 20, IsMaximized: false));

        Assert.Equal((WindowPlacementRules.MinWidth, WindowPlacementRules.MinHeight), (window.Width, window.Height));
    }

    [AvaloniaFact]
    public void Tracker_ReportsMovesAndResizes_AndKeepsNormalBoundsWhileMaximized()
    {
        using var app = new AppHarness();
        var window = new MainWindow(app.MainViewModel);
        var tracker = new WindowPlacementTracker();
        tracker.Attach(window, null);
        window.Show();
        var changes = 0;
        tracker.Changed += (_, _) => changes++;

        window.Position = new PixelPoint(33, 44);
        window.Width = 900;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new WindowPlacement(33, 44, 900, 700, false), tracker.Current);

        window.WindowState = WindowState.Maximized;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new WindowPlacement(33, 44, 900, 700, true), tracker.Current);

        window.WindowState = WindowState.Minimized; // never saved as minimized
        Dispatcher.UIThread.RunJobs();
        Assert.True(tracker.Current!.IsMaximized);
        Assert.True(changes >= 3);
        window.Close();
    }

    // ---- Pipeline list ---------------------------------------------------------------------------

    [AvaloniaFact]
    public void StepSelectedBeforeTheWindowOpens_IsShownSelected()
    {
        using var app = new AppHarness();
        Assert.True(app.PipelineList.SelectByName("Resize"));

        var window = app.ShowWindow();

        Assert.Equal(app.PipelineList.SelectedIndex, window.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "StepList").SelectedIndex);
        Assert.Equal("Resize", app.PipelineList.SelectedName);
    }

    // ---- Relaunch --------------------------------------------------------------------------------

    /// <summary>One app "session": the harness plus the startup wiring App.axaml.cs performs, over a real settings file.</summary>
    private sealed class Session : IDisposable
    {
        public Session(string settingsPath, int imageCount)
        {
            App = new AppHarness(new JsonPresetStore(JsonPresetStore.FolderBeside(settingsPath)));
            App.SetImages(imageCount);
            Store = new JsonSettingsStore(settingsPath);
            Tracker = new WindowPlacementTracker();
            Coordinator = new SettingsCoordinator(
                Store, App.Catalog, App.Layout, App.Viewport, App.Steps, App.Presets, App.ImageSource, App.PipelineList, Tracker, App.Export, App.PanelSizes, App.Theme, TimeProvider.System);
        }

        public AppHarness App { get; }

        public JsonSettingsStore Store { get; }

        public WindowPlacementTracker Tracker { get; }

        public SettingsCoordinator Coordinator { get; }

        public MainWindow? Window { get; private set; }

        public async Task StartAsync()
        {
            var saved = Coordinator.LoadAndApplyStartupState();
            Window = new MainWindow(App.MainViewModel);
            Tracker.Attach(Window, saved.Window);
            Window.Show();
            Dispatcher.UIThread.RunJobs();
            await Coordinator.RestoreImagesAsync();
            Dispatcher.UIThread.RunJobs();
        }

        public void Exit()
        {
            Window?.Close();
            Coordinator.Flush();
        }

        public void Dispose()
        {
            Coordinator.Dispose();
            App.Dispose();
        }
    }

    [AvaloniaFact]
    public async Task Relaunch_RestoresEverythingFromTheSettingsFile()
    {
        using var temp = new TempDirectory();
        var settingsPath = Path.Combine(temp.Path, "settings.json");

        using (var first = new Session(settingsPath, imageCount: 6))
        {
            await first.StartAsync();
            await first.App.LoadFolderAsync(6);
            first.App.Layout.Toggle();
            first.App.Viewport.SetScaleMode(ViewportScaleMode.FitWithoutEnlarging);
            first.App.StepOf(ProcessorTypeIds.Grayscale).IsEnabled = true;
            first.App.StepOf(ProcessorTypeIds.Resize).IsEnabled = true;
            first.App.ResizeSettings.Update(new ResizeOptions(500, 400));
            Assert.True(first.App.PipelineList.SelectByName("Resize"));
            while (first.App.PipelineList.MoveUpCommand.CanExecute(null))
            {
                first.App.PipelineList.MoveUpCommand.Execute(null); // to the top (Slice 18c)
            }

            first.App.Viewport.ShowSingle(4);
            first.Window!.Position = new PixelPoint(70, 60);
            first.Window.Width = 1111;
            Dispatcher.UIThread.RunJobs();
            first.Exit();
        }

        Assert.True(File.Exists(settingsPath));

        using var second = new Session(settingsPath, imageCount: 6);
        await second.StartAsync();

        Assert.Equal(LayoutOrientation.Horizontal, second.App.Layout.Orientation);
        Assert.Equal(ViewportScaleMode.FitWithoutEnlarging, second.App.Viewport.ScaleMode);
        Assert.Equal([ProcessorTypeIds.Resize, ProcessorTypeIds.Grayscale], second.App.Steps.Steps.Where(s => s.IsEnabled).Select(s => s.TypeId));
        Assert.Equal(ProcessorTypeIds.Resize, second.App.Steps.Steps[0].TypeId);
        Assert.Equal(0, second.App.PipelineList.SelectedIndex);
        Assert.Equal(new ResizeOptions(500, 400), second.App.ResizeSettings.Current);
        Assert.Equal("Resize", second.App.PipelineList.SelectedName);
        Assert.Equal(AppHarness.Folder, second.App.ImageSource.FolderPath);
        Assert.Equal(ViewportMode.Single, second.App.Viewport.Mode);
        Assert.Equal("image04.png", second.App.Viewport.CurrentImage?.FileName);
        Assert.Equal(new PixelPoint(70, 60), second.Window!.Position);
        Assert.Equal(1111, second.Window.Width);

        // The restored list and settings controls show the restored settings too.
        Assert.True(second.Window.GetVisualDescendants().OfType<ListBoxItem>()
            .Single(i => i.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Resize"))
            .GetVisualDescendants().OfType<CheckBox>().Single().IsChecked);
        Assert.Equal(500, second.Window.GetVisualDescendants().OfType<NumericUpDown>().Single(n => n.Name == "MaxWidthInput").Value);
        second.Exit();
    }

    [AvaloniaFact]
    public async Task Relaunch_RestoresTheControlsPanelSize_ForEachLayout()
    {
        // Slice 21: dragged with the real splitter in both layouts, then a new session over the same file.
        using var temp = new TempDirectory();
        var settingsPath = Path.Combine(temp.Path, "settings.json");
        double verticalHeight;

        using (var first = new Session(settingsPath, imageCount: 3))
        {
            await first.StartAsync();
            var workspace = first.Window!.GetVisualDescendants().OfType<SplitLayout>().Single();
            DragSplitter(workspace, new Vector(0, 50));
            verticalHeight = workspace.Pane!.Bounds.Height;

            first.App.Layout.Toggle();
            Dispatcher.UIThread.RunJobs();
            DragSplitter(workspace, new Vector(120, 0));
            Assert.Equal(MainWindowViewModel.HorizontalControlsMinimumWidth + 120, workspace.Pane.Bounds.Width);
            first.Exit();
        }

        using var second = new Session(settingsPath, imageCount: 3);
        await second.StartAsync();
        var restored = second.Window!.GetVisualDescendants().OfType<SplitLayout>().Single();

        Assert.Equal(MainWindowViewModel.HorizontalControlsMinimumWidth + 120, restored.Pane!.Bounds.Width); // the layout left on screen
        second.App.Layout.Toggle();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(verticalHeight, restored.Pane.Bounds.Height, 0.5);
        second.Exit();
    }

    private static void DragSplitter(SplitLayout layout, Vector by)
    {
        layout.Splitter.RaiseEvent(new Avalonia.Input.VectorEventArgs { RoutedEvent = Avalonia.Controls.Primitives.Thumb.DragStartedEvent });
        layout.Splitter.RaiseEvent(new Avalonia.Input.VectorEventArgs { RoutedEvent = Avalonia.Controls.Primitives.Thumb.DragDeltaEvent, Vector = by });
        layout.Splitter.RaiseEvent(new Avalonia.Input.VectorEventArgs { RoutedEvent = Avalonia.Controls.Primitives.Thumb.DragCompletedEvent, Vector = by });
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Upgrading to the step list (decision 32h) keeps every processor's settings and on/off, and the selected tab.</summary>
    [AvaloniaFact]
    public async Task AVersion1SettingsFile_ComesThroughTheUpgrade_AndIsRewrittenAsVersion2()
    {
        using var temp = new TempDirectory();
        var settingsPath = Path.Combine(temp.Path, "settings.json");
        File.WriteAllText(settingsPath, """
            {
              "version": 1,
              "activeProcessorTab": "Warp",
              "processors": {
                "flyerflipper.grayscale": { "enabled": true },
                "flyerflipper.warp": { "enabled": true, "horizontalOffsetPercent": 10, "verticalOffsetPercent": -20, "radiusPercent": 80, "intensityDegrees": 270 },
                "flyerflipper.resize": { "enabled": true, "maxWidth": 500, "maxHeight": 400 }
              }
            }
            """);

        using (var first = new Session(settingsPath, imageCount: 3))
        {
            await first.StartAsync();

            Assert.Equal(
                ["Channels", "Invert", "Grayscale", "Flip", "Rotate", "Warp", "Resize"],
                first.App.PipelineList.Items.Select(i => i.Name));
            Assert.Equal("Warp", first.App.PipelineList.SelectedName);
            Assert.Equal(
                [ProcessorTypeIds.Grayscale, ProcessorTypeIds.Warp, ProcessorTypeIds.Resize],
                first.App.Steps.Steps.Where(s => s.IsEnabled).Select(s => s.TypeId));
            Assert.Equal(new WarpOptions(10, -20, 80, 270), first.App.WarpSettings.Current);
            Assert.Equal(new ResizeOptions(500, 400), first.App.ResizeSettings.Current);
            first.App.Layout.Toggle(); // any change, so there is something to save
            first.Exit();
        }

        var text = File.ReadAllText(settingsPath);
        Assert.Contains("\"version\": 2", text);
        Assert.Contains("\"pipeline\": [", text);
        Assert.DoesNotContain("\"processors\"", text);
        Assert.Contains("\"enabled\": true", text); // on/off now belongs to the step

        using var second = new Session(settingsPath, imageCount: 3);
        await second.StartAsync();
        Assert.Equal("Warp", second.App.PipelineList.SelectedName);
        Assert.Equal(new WarpOptions(10, -20, 80, 270), second.App.WarpSettings.Current);
        Assert.True(second.App.StepOf(ProcessorTypeIds.Grayscale).IsEnabled);
        second.Exit();
    }

    [AvaloniaFact]
    public async Task Relaunch_RestoresAddedDuplicatedRenamedAndRemovedSteps()
    {
        using var temp = new TempDirectory();
        var settingsPath = Path.Combine(temp.Path, "settings.json");
        string[] names;

        using (var first = new Session(settingsPath, imageCount: 2))
        {
            await first.StartAsync();
            var list = first.App.PipelineList;
            Assert.True(list.SelectByName("Grayscale"));
            list.RemoveSelectedCommand.Execute(null);
            Assert.True(list.SelectByName("Warp"));
            first.App.WarpSettings.Update(new WarpOptions(intensityDegrees: 30));
            list.DuplicateSelectedCommand.Execute(null);          // "Warp 2", a copy of the 30° Warp
            list.SelectedItem!.BeginRename();
            list.SelectedItem.EditName = "Second ripple";
            list.SelectedItem.CommitRename();
            list.AddStep(ProcessorTypeIds.Invert);                // "Invert 2", after it, on
            names = [.. list.Items.Select(i => i.Name)];
            Dispatcher.UIThread.RunJobs();
            first.Exit();
        }

        Assert.Equal(["Channels", "Invert", "Flip", "Rotate", "Warp", "Second ripple", "Invert 2", "Resize"], names);
        Assert.DoesNotContain("\"label\": null", File.ReadAllText(settingsPath)); // no label is no property

        using var second = new Session(settingsPath, imageCount: 2);
        await second.StartAsync();

        Assert.Equal(names, second.App.PipelineList.Items.Select(i => i.Name));
        Assert.Equal("Invert 2", second.App.PipelineList.SelectedName);
        var ripple = second.App.Steps.Steps.Single(s => s.DisplayName == "Second ripple");
        Assert.Equal(new WarpOptions(intensityDegrees: 30), ((ProcessorSettings<WarpOptions>)ripple.Instance!.Settings).Current);
        Assert.Equal(
            ["Invert 2"],
            second.App.Steps.Steps.Where(s => s.IsEnabled).Select(s => s.DisplayName));
    }

    [AvaloniaFact]
    public async Task Relaunch_KeepsThePresets_AndTheCurrentPreset_WithItsEditedMark()
    {
        using var temp = new TempDirectory();
        var settingsPath = Path.Combine(temp.Path, "settings.json");

        using (var first = new Session(settingsPath, imageCount: 2))
        {
            await first.StartAsync();
            first.App.StepOf(ProcessorTypeIds.Warp).IsEnabled = true;
            first.App.PresetNameDialog.Answers.Enqueue("Wavy");
            await first.App.PresetsViewModel.SaveAsCommand.ExecuteAsync(null);
            first.App.StepOf(ProcessorTypeIds.Flip).IsEnabled = true; // edited since
            Dispatcher.UIThread.RunJobs();
            first.Exit();
        }

        Assert.True(File.Exists(Path.Combine(temp.Path, "presets", "Wavy.json")));
        Assert.Contains("\"preset\": \"Wavy\"", File.ReadAllText(settingsPath));

        using (var second = new Session(settingsPath, imageCount: 2))
        {
            await second.StartAsync();
            Assert.Equal("Wavy*", second.App.PresetsViewModel.ButtonText);
            Assert.True(second.App.StepOf(ProcessorTypeIds.Flip).IsEnabled); // the steps as left, not the preset's

            second.App.PresetsViewModel.LoadCommand.Execute("Wavy");
            Assert.Equal("Wavy", second.App.PresetsViewModel.ButtonText);
            Assert.False(second.App.StepOf(ProcessorTypeIds.Flip).IsEnabled);
            Dispatcher.UIThread.RunJobs();
            second.Exit();
        }

        // Deleted outside the app: no preset is current any more, and the steps stay as they were.
        File.Delete(Path.Combine(temp.Path, "presets", "Wavy.json"));
        using var third = new Session(settingsPath, imageCount: 2);
        await third.StartAsync();
        Assert.Equal("Presets", third.App.PresetsViewModel.ButtonText);
        Assert.True(third.App.StepOf(ProcessorTypeIds.Warp).IsEnabled);
    }
}
