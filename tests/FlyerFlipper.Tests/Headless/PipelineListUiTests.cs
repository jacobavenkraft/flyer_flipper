using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.Tests.Headless;

public class PipelineListUiTests
{
    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        window.KeyPressQwerty(key, modifiers);
        window.KeyReleaseQwerty(key, modifiers);
        Dispatcher.UIThread.RunJobs();
    }

    private static NumericUpDown ShowResizeTab(AppHarness app, Window window, string inputName)
    {
        Assert.True(app.PipelineList.SelectByName("Resize"));
        Dispatcher.UIThread.RunJobs();
        return window.GetVisualDescendants().OfType<NumericUpDown>().Single(n => n.Name == inputName);
    }

    private static ListBox StepList(Window window)
        => window.GetVisualDescendants().OfType<ListBox>().Single(l => l.Name == "StepList");

    private static ContentControl StepSettings(Window window)
        => window.GetVisualDescendants().OfType<ContentControl>().Single(c => c.Name == "StepSettings");

    /// <summary>The on/off checkbox in the row named <paramref name="name"/>.</summary>
    private static CheckBox RowCheckBox(Window window, string name)
        => StepList(window).GetVisualDescendants().OfType<ListBoxItem>()
            .Single(i => i.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == name))
            .GetVisualDescendants().OfType<CheckBox>().Single();

    [AvaloniaFact]
    public void RowsAppearInDefaultOrder_BelowTheFolderInput_AllOff()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();

        var list = StepList(window);

        // The shipped default order (ProcessorOrder), before any move.
        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Rotate", "Warp", "Resize"], app.PipelineList.Items.Select(i => i.Name));
        Assert.Equal(7, list.ItemCount);
        Assert.All(list.GetVisualDescendants().OfType<CheckBox>(), c => Assert.False(c.IsChecked));
        var folderBox = window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "FolderPathInput");
        Assert.True(folderBox.TranslatePoint(default, window)!.Value.Y < list.TranslatePoint(default, window)!.Value.Y);
    }

    [AvaloniaFact]
    public void TheFolderAndTheSteps_AreHeadedSections_WithALineBetween_AndTheStepsSectionHidesWithTheList()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Control Named(string name) => window.GetVisualDescendants().OfType<Control>().Single(c => c.Name == name);
        double Top(string name) => Named(name).TranslatePoint(default, window)!.Value.Y;

        Assert.Equal("IMAGES", ((TextBlock)Named("ImagesHeading")).Text);
        Assert.Equal("PROCESSING STEPS", ((TextBlock)Named("PipelineHeading")).Text);
        Assert.True(Top("ImagesHeading") < Top("FolderPathInput"));
        Assert.True(Top("FolderPathInput") < Top("SectionDivider"));
        Assert.True(Top("SectionDivider") < Top("PipelineHeading"));
        Assert.True(Top("PipelineHeading") < Top("StepList"));

        app.Steps.Load([new(Guid.NewGuid(), "someplugin.sepia", true, default)]); // no step with a view
        Dispatcher.UIThread.RunJobs();

        Assert.False(Named("PipelineHeader").IsVisible);
        Assert.True(Named("ImagesHeading").IsVisible);
    }

    [AvaloniaFact]
    public void ARowsCheckbox_TurnsItsStepOnAndOff()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var grayscale = app.StepOf(ProcessorTypeIds.Grayscale);

        RowCheckBox(window, "Grayscale").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        Assert.True(grayscale.IsEnabled);
        Assert.Contains(grayscale.Instance!.Processor, app.Pipeline.Processors);

        RowCheckBox(window, "Grayscale").IsChecked = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(grayscale.IsEnabled);
        Assert.DoesNotContain(grayscale.Instance!.Processor, app.Pipeline.Processors);
    }

    [AvaloniaFact]
    public void AStepTurnedOnElsewhere_TicksItsRow()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();

        app.StepOf(ProcessorTypeIds.Invert).IsEnabled = true;
        Dispatcher.UIThread.RunJobs();

        Assert.True(RowCheckBox(window, "Invert").IsChecked);
    }

    [AvaloniaFact]
    public void Space_TurnsTheSelectedStepOnAndOff()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Warp"));
        Dispatcher.UIThread.RunJobs();
        StepList(window).GetVisualDescendants().OfType<ListBoxItem>().ElementAt(5).Focus();
        Dispatcher.UIThread.RunJobs();

        Press(window, PhysicalKey.Space);
        Assert.True(app.StepOf(ProcessorTypeIds.Warp).IsEnabled);

        Press(window, PhysicalKey.Space);
        Assert.False(app.StepOf(ProcessorTypeIds.Warp).IsEnabled);
    }

    private static string[] RowNames(Window window)
        => [.. StepList(window).GetVisualDescendants().OfType<ListBoxItem>()
            .Select(i => i.GetVisualDescendants().OfType<TextBlock>().Single().Text!)];

    private static Button NamedButton(Window window, string name)
        => window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == name);

    [AvaloniaFact]
    public void CtrlUpAndDown_MoveTheSelectedRow_AndKeepTheFocusOnIt()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Warp"));
        Dispatcher.UIThread.RunJobs();
        StepList(window).GetVisualDescendants().OfType<ListBoxItem>().ElementAt(5).Focus();
        Dispatcher.UIThread.RunJobs();

        Press(window, PhysicalKey.ArrowUp, RawInputModifiers.Control);
        Press(window, PhysicalKey.ArrowUp, RawInputModifiers.Control); // still focused, so it moves again

        Assert.Equal(["Channels", "Invert", "Grayscale", "Warp", "Flip", "Rotate", "Resize"], RowNames(window));
        Assert.Equal("Warp", app.PipelineList.SelectedName);
        Assert.Equal(3, StepList(window).SelectedIndex);
        var focused = Assert.IsType<ListBoxItem>(window.FocusManager!.GetFocusedElement());
        Assert.Equal("Warp", ((FlyerFlipper.UI.ViewModels.PipelineStepItem)focused.DataContext!).Name);

        Press(window, PhysicalKey.ArrowDown, RawInputModifiers.Control);

        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Warp", "Rotate", "Resize"], RowNames(window));
        Assert.Equal(ProcessorTypeIds.Warp, app.Steps.Steps[4].TypeId);
    }

    [AvaloniaFact]
    public void TheButtons_MoveTheSelectedRow_AndAreOffAtTheEnds()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var (up, down) = (NamedButton(window, "MoveUpButton"), NamedButton(window, "MoveDownButton"));
        Assert.True(app.PipelineList.SelectByName("Resize")); // the last row
        Dispatcher.UIThread.RunJobs();
        Assert.True(up.IsEffectivelyEnabled);
        Assert.False(down.IsEffectivelyEnabled);

        up.Command!.Execute(null);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Rotate", "Resize", "Warp"], RowNames(window));
        Assert.True(down.IsEffectivelyEnabled);

        StepList(window).SelectedIndex = 0;
        Dispatcher.UIThread.RunJobs();
        Assert.False(up.IsEffectivelyEnabled);
        Assert.True(down.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public void MovingAStep_KeepsItsSettingsOnShow()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Rotate"));
        Dispatcher.UIThread.RunJobs();
        var shown = StepSettings(window).Content;

        app.PipelineList.MoveDownCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Rotate", app.PipelineList.SelectedName);
        Assert.Same(shown, StepSettings(window).Content); // the same control, not a new one
    }

    [AvaloniaFact]
    public void SelectingARow_ShowsThatStepsSettings()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();

        StepList(window).SelectedIndex = 4; // Rotate
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Rotate", app.PipelineList.SelectedName);
        Assert.IsType<FlyerFlipper.UI.Views.Processors.RotateSettingsView>(StepSettings(window).Content);
        Assert.True(StepSettings(window).GetVisualDescendants().OfType<RadioButton>().Any());
    }

    [AvaloniaFact]
    public void TheSettingsSitBesideTheList_InTheVerticalLayout_AndBelowIt_InTheHorizontal()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Warp"));
        Dispatcher.UIThread.RunJobs();

        var list = StepList(window);
        var settings = StepSettings(window);
        var listBox = list.Bounds.Translate(list.TranslatePoint(default, window)!.Value - list.Bounds.Position);
        var settingsAt = settings.TranslatePoint(default, window)!.Value;
        Assert.True(settingsAt.X >= listBox.Right, $"settings at {settingsAt}, list {listBox}");
        Assert.True(settingsAt.Y < listBox.Bottom);

        app.Layout.Toggle(); // horizontal: the controls become a narrow column
        Dispatcher.UIThread.RunJobs();

        listBox = list.Bounds.Translate(list.TranslatePoint(default, window)!.Value - list.Bounds.Position);
        settingsAt = settings.TranslatePoint(default, window)!.Value;
        Assert.True(settingsAt.Y >= listBox.Bottom, $"settings at {settingsAt}, list {listBox}");
    }

    [AvaloniaFact]
    public void ChannelCombos_ApplyImmediately_AndFollowRestoredSettings()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Channels"));
        Dispatcher.UIThread.RunJobs();

        var red = window.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "RedSource");
        red.SelectedItem = ColorChannel.Blue;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new ChannelMapOptions(red: ColorChannel.Blue), app.ChannelMapSettings.Current);

        // Settings restored from disk have to move the selections.
        app.ChannelMapSettings.Update(new ChannelMapOptions(blue: ColorChannel.Green));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(ColorChannel.Red, red.SelectedItem);
        Assert.Equal(
            ColorChannel.Green,
            window.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "BlueSource").SelectedItem);
    }

    [AvaloniaFact]
    public void FlipCheckboxes_ApplyImmediately()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Flip"));
        Dispatcher.UIThread.RunJobs();

        StepSettings(window).GetVisualDescendants().OfType<CheckBox>().Single(c => Equals(c.Content, "Mirror top ↕ bottom")).IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new FlipOptions(MirrorVertically: true), app.FlipSettings.Current);
    }

    [AvaloniaFact]
    public void RotateRadioButtons_ApplyImmediately_AndFollowRestoredSettings()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Rotate"));
        Dispatcher.UIThread.RunJobs();

        var oneEighty = window.GetVisualDescendants().OfType<RadioButton>().Single(r => Equals(r.Content, "180°"));
        oneEighty.Command!.Execute(oneEighty.CommandParameter);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new RotateOptions(RotationAngle.Clockwise180), app.RotateSettings.Current);

        // An angle restored from disk has to move the selection, which is why IsChecked is bound one-way.
        app.RotateSettings.Update(new RotateOptions(RotationAngle.Clockwise90));
        Dispatcher.UIThread.RunJobs();

        Assert.False(oneEighty.IsChecked);
        Assert.True(window.GetVisualDescendants().OfType<RadioButton>()
            .Single(r => Equals(r.Content, "90° clockwise")).IsChecked);
    }

    [AvaloniaFact]
    public void WarpInputs_ApplyImmediately_AndFollowRestoredSettings()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Warp"));
        Dispatcher.UIThread.RunJobs();

        // These commit on Enter or focus loss (decision 15b), so type them as a user would.
        Type(window, "HorizontalOffsetInput", "-30");
        Type(window, "VerticalOffsetInput", "25");
        Type(window, "RadiusInput", "150");
        Type(window, "IntensityInput", "90");

        Assert.Equal(
            new WarpOptions(horizontalOffsetPercent: -30, verticalOffsetPercent: 25, radiusPercent: 150, intensityDegrees: 90),
            app.WarpSettings.Current);

        // Settings restored from disk have to move the inputs.
        app.WarpSettings.Update(new WarpOptions(horizontalOffsetPercent: 5, verticalOffsetPercent: -5, radiusPercent: 80, intensityDegrees: -45));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(5, Input(window, "HorizontalOffsetInput").Value);
        Assert.Equal(-5, Input(window, "VerticalOffsetInput").Value);
        Assert.Equal(80, Input(window, "RadiusInput").Value);
        Assert.Equal(-45, Input(window, "IntensityInput").Value);

        static NumericUpDown Input(Window window, string name)
            => window.GetVisualDescendants().OfType<NumericUpDown>().Single(n => n.Name == name);

        void Type(Window w, string name, string text)
        {
            var box = Input(w, name).GetVisualDescendants().OfType<TextBox>().Single();
            box.Focus();
            box.SelectAll();
            Dispatcher.UIThread.RunJobs();
            w.KeyTextInput(text);
            Dispatcher.UIThread.RunJobs();
            Press(w, PhysicalKey.Enter);
        }
    }

    [AvaloniaFact]
    public void TypingInMaxWidth_DoesNotApplyUntilEnter()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var input = ShowResizeTab(app, window, "MaxWidthInput");
        var textBox = input.GetVisualDescendants().OfType<TextBox>().Single();
        textBox.Focus();
        textBox.SelectAll();
        Dispatcher.UIThread.RunJobs();

        window.KeyTextInput("500");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(800, app.ResizeSettings.Current.MaxWidth);

        Press(window, PhysicalKey.Enter);
        Assert.Equal(500, app.ResizeSettings.Current.MaxWidth);
    }

    [AvaloniaFact]
    public void TypingInMaxHeight_AppliesWhenFocusLeaves()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var input = ShowResizeTab(app, window, "MaxHeightInput");
        var textBox = input.GetVisualDescendants().OfType<TextBox>().Single();
        textBox.Focus();
        textBox.SelectAll();
        Dispatcher.UIThread.RunJobs();

        window.KeyTextInput("640");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(800, app.ResizeSettings.Current.MaxHeight);

        window.GetVisualDescendants().OfType<NumericUpDown>().Single(n => n.Name == "MaxWidthInput").GetVisualDescendants().OfType<TextBox>().Single().Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(640, app.ResizeSettings.Current.MaxHeight);
    }

    [AvaloniaFact]
    public void SpinnerArrow_AppliesImmediately()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var input = ShowResizeTab(app, window, "MaxWidthInput");
        input.GetVisualDescendants().OfType<TextBox>().Single().Focus();
        Dispatcher.UIThread.RunJobs();

        Press(window, PhysicalKey.ArrowUp);

        Assert.Equal(810, app.ResizeSettings.Current.MaxWidth);
    }
}
