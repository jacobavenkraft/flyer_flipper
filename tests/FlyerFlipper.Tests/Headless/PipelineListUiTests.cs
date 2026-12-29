using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.Views.Processors;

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

        // The shipped default order (DefaultPipeline), before any move.
        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Rotate", "Warp", "Resize"], app.PipelineList.Items.Select(i => i.Name));
        Assert.Equal(7, list.ItemCount);
        Assert.All(list.GetVisualDescendants().OfType<CheckBox>(), c => Assert.False(c.IsChecked));
        var folderBox = window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "FolderPathInput");
        Assert.True(folderBox.TranslatePoint(default, window)!.Value.Y < list.TranslatePoint(default, window)!.Value.Y);
    }

    [AvaloniaFact]
    public void TheFolderAndTheSteps_AreHeadedSections_WithALineBetween_AndAnEmptyListSaysHowToAddAStep()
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

        Assert.True(Named("PipelineHeader").IsVisible); // still there, so a step can be added
        Assert.True(Named("EmptyHint").IsVisible);
        Assert.True(Named("AddButton").IsEffectivelyEnabled);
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
            .Select(i => i.GetVisualDescendants().OfType<TextBlock>().First(t => t.FindAncestorOfType<TextBox>() is null).Text!)];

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

    private static void FocusSelectedRow(AppHarness app, Window window)
    {
        Dispatcher.UIThread.RunJobs();
        StepList(window).ContainerFromIndex(app.PipelineList.SelectedIndex)!.Focus();
        Dispatcher.UIThread.RunJobs();
    }

    private static TextBox RenameBox(Window window)
        => StepList(window).GetVisualDescendants().OfType<TextBox>().Single(t => t.IsEffectivelyVisible);

    [AvaloniaFact]
    public void DeleteAndCtrlD_RemoveAndDuplicateTheSelectedRow()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Flip"));
        FocusSelectedRow(app, window);

        Press(window, PhysicalKey.D, RawInputModifiers.Control);
        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Flip 2", "Rotate", "Warp", "Resize"], RowNames(window));
        Assert.Equal("Flip 2", app.PipelineList.SelectedName);

        Press(window, PhysicalKey.Delete);
        Press(window, PhysicalKey.Delete); // focus stayed on the list, on the row that took the place
        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Warp", "Resize"], RowNames(window));
        Assert.Equal("Warp", app.PipelineList.SelectedName);
    }

    [AvaloniaFact]
    public void F2_RenamesTheSelectedRowInPlace_EnterKeepsTheName_AndTheListHasTheFocusAgain()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Warp"));
        FocusSelectedRow(app, window);

        Press(window, PhysicalKey.F2);
        var box = RenameBox(window);
        Assert.True(box.IsFocused);
        Assert.Equal("Warp", box.Text);
        Assert.Equal((0, 4), (box.SelectionStart, box.SelectionEnd)); // all selected, so typing replaces it

        window.KeyTextInput("Big ripple"); // the space goes into the name, not to the step's on/off
        Dispatcher.UIThread.RunJobs();
        Assert.False(app.StepOf(ProcessorTypeIds.Warp).IsEnabled);
        Press(window, PhysicalKey.Enter);

        Assert.Equal("Big ripple", app.StepOf(ProcessorTypeIds.Warp).Label);
        Assert.Contains("Big ripple", RowNames(window));
        Assert.DoesNotContain(StepList(window).GetVisualDescendants().OfType<TextBox>(), t => t.IsEffectivelyVisible);
        Assert.IsType<ListBoxItem>(window.FocusManager!.GetFocusedElement());

        Press(window, PhysicalKey.Space); // the list's keys work again
        Assert.True(app.StepOf(ProcessorTypeIds.Warp).IsEnabled);
    }

    /// <summary>
    /// Types as Windows does: each key goes down first, and its character follows only if the key-down was not
    /// handled (a handled key-down drops it). Headless KeyTextInput alone skips the key-down, which hid a bug
    /// where nothing could be typed into the rename box.
    /// </summary>
    private static void TypeAsWindowsDoes(TextBox box, string text)
    {
        foreach (var c in text)
        {
            var key = c == ' ' ? Key.Space : Enum.Parse<Key>(char.ToUpperInvariant(c).ToString());
            var down = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyModifiers = char.IsUpper(c) ? KeyModifiers.Shift : KeyModifiers.None };
            box.RaiseEvent(down);
            if (!down.Handled)
            {
                box.RaiseEvent(new TextInputEventArgs { RoutedEvent = InputElement.TextInputEvent, Text = c.ToString() });
            }

            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaFact]
    public void TheRenameBox_TakesTypedLettersAndSpaces_WhenEachKeyGoesDownFirst()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Warp"));
        FocusSelectedRow(app, window);
        Press(window, PhysicalKey.F2);
        var box = RenameBox(window);
        var rows = RowNames(window);

        TypeAsWindowsDoes(box, "Big Wave");
        Assert.Equal("Big Wave", box.Text);
        Assert.False(app.StepOf(ProcessorTypeIds.Warp).IsEnabled); // Space typed a space; it did not toggle the step

        Press(window, PhysicalKey.Backspace); // edits the name...
        Press(window, PhysicalKey.Delete); // ...and does not remove the step
        Press(window, PhysicalKey.D, RawInputModifiers.Control); // nor duplicate it
        Press(window, PhysicalKey.ArrowUp, RawInputModifiers.Control); // nor move it
        Assert.Equal(rows, RowNames(window));
        Assert.Equal("Big Wav", box.Text);
        Press(window, PhysicalKey.Enter);

        Assert.Equal("Big Wav", app.StepOf(ProcessorTypeIds.Warp).Label);
    }

    [AvaloniaFact]
    public void DoubleClickingARowsName_RenamesIt_ButDoubleClickingItsCheckbox_DoesNot()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var row = StepList(window).GetVisualDescendants().OfType<ListBoxItem>().ElementAt(3); // Flip
        Point Centre(Visual v) => v.TranslatePoint(new Point(v.Bounds.Width / 2, v.Bounds.Height / 2), window)!.Value;
        void DoubleClick(Point at)
        {
            window.MouseDown(at, MouseButton.Left);
            window.MouseUp(at, MouseButton.Left);
            window.MouseDown(at, MouseButton.Left);
            window.MouseUp(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        DoubleClick(Centre(row.GetVisualDescendants().OfType<CheckBox>().Single()));
        Assert.False(app.PipelineList.Items[3].IsEditing);

        DoubleClick(Centre(row.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == "Flip")));
        Assert.Equal("Flip", app.PipelineList.SelectedName);
        Assert.True(app.PipelineList.Items[3].IsEditing);
        Assert.True(RenameBox(window).IsFocused);
    }

    [AvaloniaFact]
    public void ClickingAwayDuringARename_KeepsTheTypedName()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Invert"));
        FocusSelectedRow(app, window);
        Press(window, PhysicalKey.F2);
        window.KeyTextInput("Negative");

        window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "FolderPathInput").Focus();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Negative", app.StepOf(ProcessorTypeIds.Invert).Label);
        Assert.False(app.PipelineList.SelectedItem!.IsEditing);
        Assert.True(window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "FolderPathInput").IsFocused);
    }

    [AvaloniaFact]
    public void EscapeDuringARename_KeepsTheOldName()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Rotate"));
        FocusSelectedRow(app, window);

        Press(window, PhysicalKey.F2);
        window.KeyTextInput("Turn");
        Press(window, PhysicalKey.Escape);

        Assert.Null(app.StepOf(ProcessorTypeIds.Rotate).Label);
        Assert.Contains("Rotate", RowNames(window));
    }

    [AvaloniaFact]
    public void TheAddButton_OffersEveryType_AndAStepIsAddedAfterTheSelectedOne()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        Assert.True(app.PipelineList.SelectByName("Channels"));
        var add = NamedButton(window, "AddButton");
        var menu = Assert.IsType<MenuFlyout>(add.Flyout);

        menu.ShowAt(add);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Rotate", "Warp", "Resize", "Grain", "Glitch bands", "Block displacement", "Palette remap"], menu.Items.Cast<FlyerFlipper.UI.ViewModels.AddStepOption>().Select(o => o.Name));
        menu.Items.Cast<FlyerFlipper.UI.ViewModels.AddStepOption>().Single(o => o.Name == "Grayscale").Command.Execute(null);
        menu.Hide();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["Channels", "Grayscale 2", "Invert", "Grayscale"], RowNames(window)[..4]);
        Assert.Equal("Grayscale 2", app.PipelineList.SelectedName);
        Assert.IsType<FlyerFlipper.UI.Views.Processors.GrayscaleSettingsView>(StepSettings(window).Content);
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
    public void GrainInputs_ApplyOnCommit_AndFollowRestoredSettings()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.PipelineList.AddOptions.Single(o => o.Name == "Grain").Command.Execute(null);
        Dispatcher.UIThread.RunJobs();

        Type("AmountInput", "35");
        Type("SizeInput", "0.25");
        Type("SeedInput", "-12");
        var colored = window.GetVisualDescendants().OfType<CheckBox>().Single(c => c.Name == "ColoredCheckBox");
        colored.IsChecked = true;

        Assert.Equal(new GrainOptions(35, 0.25, true, -12), app.GrainSettings.Current);

        app.GrainSettings.Update(new GrainOptions(10, 2, false, 99));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal((10m, 2m, 99m), (Input("AmountInput").Value, Input("SizeInput").Value, Input("SeedInput").Value));
        Assert.False(colored.IsChecked);

        NumericUpDown Input(string name)
            => window.GetVisualDescendants().OfType<NumericUpDown>().Single(n => n.Name == name);

        void Type(string name, string text)
        {
            var box = Input(name).GetVisualDescendants().OfType<TextBox>().Single();
            box.Focus();
            box.SelectAll();
            window.KeyTextInput(text);
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaFact]
    public void GlitchBandsInputs_ApplyOnCommit_AndFollowRestoredSettings()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.PipelineList.AddOptions.Single(o => o.Name == "Glitch bands").Command.Execute(null);
        Dispatcher.UIThread.RunJobs();

        Type("CoverageInput", "45");
        Type("BandSizeInput", "2.5");
        Type("ShiftInput", "-15");
        Type("ColorSplitInput", "0.3");
        Type("SeedInput", "12");
        var orientation = window.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "OrientationInput");
        orientation.SelectedItem = BandOrientation.Vertical;

        Assert.Equal(new GlitchBandsOptions(45, 2.5, -15, 0.3, BandOrientation.Vertical, 12), app.GlitchBandsSettings.Current);

        app.GlitchBandsSettings.Update(new GlitchBandsOptions(10, 2, 3, 4, BandOrientation.Horizontal, 99));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(
            new decimal?[] { 10, 2, 3, 4, 99 },
            new[] { "CoverageInput", "BandSizeInput", "ShiftInput", "ColorSplitInput", "SeedInput" }.Select(n => Input(n).Value));
        Assert.Equal(BandOrientation.Horizontal, orientation.SelectedItem);

        NumericUpDown Input(string name)
            => window.GetVisualDescendants().OfType<NumericUpDown>().Single(n => n.Name == name);

        void Type(string name, string text)
        {
            var box = Input(name).GetVisualDescendants().OfType<TextBox>().Single();
            box.Focus();
            box.SelectAll();
            window.KeyTextInput(text);
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaFact]
    public void BlockDisplacementInputs_ApplyOnCommit_AndFollowRestoredSettings()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.PipelineList.AddOptions.Single(o => o.Name == "Block displacement").Command.Execute(null);
        Dispatcher.UIThread.RunJobs();

        Type("CoverageInput", "150");
        Type("BlockWidthInput", "2.5");
        Type("BlockHeightInput", "8");
        Type("DistanceInput", "40");
        Type("SeedInput", "-12");

        Assert.Equal(new BlockDisplacementOptions(150, 2.5, 8, 40, -12), app.BlockDisplacementSettings.Current);

        app.BlockDisplacementSettings.Update(new BlockDisplacementOptions(10, 2, 3, 4, 99));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(
            new decimal?[] { 10, 2, 3, 4, 99 },
            new[] { "CoverageInput", "BlockWidthInput", "BlockHeightInput", "DistanceInput", "SeedInput" }.Select(n => Input(n).Value));

        NumericUpDown Input(string name)
            => window.GetVisualDescendants().OfType<NumericUpDown>().Single(n => n.Name == name);

        void Type(string name, string text)
        {
            var box = Input(name).GetVisualDescendants().OfType<TextBox>().Single();
            box.Focus();
            box.SelectAll();
            window.KeyTextInput(text);
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaFact]
    public void PaletteRemapPanel_EditsTheColours_AndFollowsRestoredSettings()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.PipelineList.AddOptions.Single(o => o.Name == "Palette remap").Command.Execute(null);
        Dispatcher.UIThread.RunJobs();

        // Showing the colours in the pickers must not change them.
        Assert.Equal(new PaletteRemapOptions(), app.PaletteRemapSettings.Current);
        Assert.Equal(3, Pickers("source").Length);
        Assert.Equal([true, false, false], Pickers("target").Select(p => p.IsEnabled));

        // Picked colours apply after a moment, or at once together with any other change.
        Pickers("source")[0].Color = Color.FromRgb(10, 20, 30);
        Pickers("target")[0].Color = Color.FromRgb(40, 50, 60);
        Assert.Equal(new PaletteRemapOptions(), app.PaletteRemapSettings.Current);
        var keep = window.GetVisualDescendants().OfType<CheckBox>().Where(c => c.Classes.Contains("keep")).ToArray();
        keep[1].IsChecked = false;
        Pickers("target")[1].Color = Color.FromRgb(70, 80, 90);
        Click(window.GetVisualDescendants().OfType<Button>().Last(b => b.Classes.Contains("remove")));
        Assert.Equal(
            [new(new RgbColor(10, 20, 30), new RgbColor(40, 50, 60)), new(new RgbColor(0, 0, 0), new RgbColor(70, 80, 90))],
            app.PaletteRemapSettings.Current.Colors);

        Click(window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "AddColorButton"));
        Click(window.GetVisualDescendants().OfType<RadioButton>().Single(r => Equals(r.Content, "Keep original")));
        Click(window.GetVisualDescendants().OfType<RadioButton>().Single(r => Equals(r.Content, "Image so far")));
        Assert.Equal(PaletteMatching.ImageSoFar, app.PaletteRemapSettings.Current.MatchColorsIn);
        Assert.Equal(new PaletteEntry(new RgbColor(128, 128, 128)), app.PaletteRemapSettings.Current.Colors[2]);
        Assert.Equal(PaletteBrightness.KeepOriginal, app.PaletteRemapSettings.Current.Brightness);

        app.PaletteRemapSettings.Update(new PaletteRemapOptions([new(new RgbColor(1, 2, 3))], 33));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Color.FromRgb(1, 2, 3), Assert.Single(Pickers("source")).Color);
        Assert.Equal(33, window.GetVisualDescendants().OfType<NumericUpDown>().Single(n => n.Name == "ToleranceInput").Value);
        Assert.True(window.GetVisualDescendants().OfType<RadioButton>().Single(r => Equals(r.Content, "Match new colour")).IsChecked);
        Assert.True(window.GetVisualDescendants().OfType<RadioButton>().Single(r => Equals(r.Content, "Original image")).IsChecked);

        ColorPicker[] Pickers(string name)
            => [.. window.GetVisualDescendants().OfType<ColorPicker>().Where(p => p.Classes.Contains(name))];

        static void Click(Button button)
        {
            button.Command!.Execute(button.CommandParameter);
            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaFact]
    public void AKeptColour_StillHasItsNewColour_AfterItsPanelIsMadeAgain()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.PipelineList.AddOptions.Single(o => o.Name == "Palette remap").Command.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var yellow = Color.FromRgb(255, 216, 0);

        Target().Color = yellow;
        Keep().IsChecked = true;
        var firstPicker = Target();
        var step = app.PipelineList.SelectedStepId!.Value;
        app.PipelineList.SelectByName("Grayscale");
        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain(window.GetVisualDescendants(), v => v is ColorPicker);
        app.PipelineList.SelectStep(step);
        Dispatcher.UIThread.RunJobs();

        Assert.NotSame(firstPicker, Target());
        Assert.Equal((true, false, yellow), (Keep().IsChecked, Target().IsEnabled, Target().Color));
        Assert.False(app.PaletteRemapSettings.Current.HasEffect);

        Keep().IsChecked = false;
        Assert.Equal(new PaletteEntry(new RgbColor(200, 16, 32), new RgbColor(255, 216, 0)), app.PaletteRemapSettings.Current.Colors[0]);

        ColorPicker Target() => window.GetVisualDescendants().OfType<ColorPicker>().First(p => p.Classes.Contains("target"));
        CheckBox Keep() => window.GetVisualDescendants().OfType<CheckBox>().First(c => c.Classes.Contains("keep"));
    }

    [AvaloniaFact]
    public async Task APickedColour_AppliesByItselfAfterAMoment()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.PipelineList.AddOptions.Single(o => o.Name == "Palette remap").Command.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var changes = 0;
        app.PaletteRemapSettings.Changed += (_, _) => changes++;

        // A drag through several colours is one change.
        var picker = window.GetVisualDescendants().OfType<ColorPicker>().First(p => p.Classes.Contains("target"));
        for (byte i = 1; i <= 5; i++)
        {
            picker.Color = Color.FromRgb(i, i, i);
        }

        for (var i = 0; i < 100 && changes == 0; i++)
        {
            await Task.Delay(50);
        }

        Assert.Equal(1, changes);
        Assert.Equal(new RgbColor(5, 5, 5), app.PaletteRemapSettings.Current.Colors[0].Target);
    }

    [AvaloniaFact]
    public void PaletteRemapOptions_AllFitInTheNarrowSidePanel()
    {
        using var app = new AppHarness();
        app.Layout.SetOrientation(LayoutOrientation.Horizontal);
        var window = app.ShowWindow();
        app.PipelineList.AddOptions.Single(o => o.Name == "Palette remap").Command.Execute(null);
        app.PaletteRemapSettings.Update(new PaletteRemapOptions(sourcePalette: PaletteSource.AverageOfImages)); // shows the most
        Dispatcher.UIThread.RunJobs();

        var view = window.GetVisualDescendants().OfType<PaletteRemapSettingsView>().Single();
        var options = view.GetVisualDescendants().OfType<RadioButton>().ToArray();
        Assert.Equal(7, options.Length);
        Control[] all = [.. options, .. view.GetVisualDescendants().OfType<Button>().Where(b => b.Name is "AddColorButton" or "DetectButton" or "ScanButton")];
        Assert.Equal(10, all.Length);
        Assert.All(all, o => Assert.InRange(o.TranslatePoint(new Point(o.Bounds.Width, 0), view)!.Value.X, 0, view.Bounds.Width));
    }

    [AvaloniaFact]
    public void SettingsTallerThanTheSidePanel_CanBeScrolledTo_AndNeedNoScrollingInTheVerticalLayout()
    {
        using var app = new AppHarness();
        app.Layout.SetOrientation(LayoutOrientation.Horizontal);
        var window = app.ShowWindow(); // 700 high
        app.PipelineList.AddOptions.Single(o => o.Name == "Palette remap").Command.Execute(null);
        app.PaletteRemapSettings.Update(new PaletteRemapOptions(sourcePalette: PaletteSource.AverageOfImages));
        Dispatcher.UIThread.RunJobs();
        var scroller = window.GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == "SettingsScroller");
        var last = window.GetVisualDescendants().OfType<RadioButton>().Single(r => Equals(r.Content, "Image so far"));
        Assert.True(Bottom() > window.Bounds.Height);

        last.BringIntoView();
        Dispatcher.UIThread.RunJobs();
        Assert.True(Bottom() <= window.Bounds.Height);

        app.Layout.SetOrientation(LayoutOrientation.Vertical);
        app.PaletteRemapSettings.Update(new PaletteRemapOptions());
        Dispatcher.UIThread.RunJobs();
        Assert.True(scroller.Extent.Height <= scroller.Viewport.Height + 0.5, $"{scroller.Extent.Height} in {scroller.Viewport.Height}");

        double Bottom() => last.TranslatePoint(new Point(0, last.Bounds.Height), window)!.Value.Y;
    }

    [AvaloniaFact]
    public void ALongPalette_ScrollsInsteadOfPushingTheImagesDown()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.PipelineList.AddOptions.Single(o => o.Name == "Palette remap").Command.Execute(null);
        app.PaletteRemapSettings.Update(new PaletteRemapOptions([.. Enumerable.Range(0, 20).Select(i => new PaletteEntry(new RgbColor((byte)i, 0, 0)))]));
        Dispatcher.UIThread.RunJobs();

        var scroller = window.GetVisualDescendants().OfType<ScrollViewer>().Single(s => s.Name == "ColorScroller");

        Assert.InRange(scroller.Bounds.Height, 100, 148);
        Assert.True(scroller.Extent.Height > scroller.Viewport.Height);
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
    public void ResizeMode_ShowsTheInputsItUses_AndApplies()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var width = ShowResizeTab(app, window, "MaxWidthInput");
        var percent = window.GetVisualDescendants().OfType<NumericUpDown>().Single(n => n.Name == "PercentInput");
        var mode = window.GetVisualDescendants().OfType<ComboBox>().Single(c => c.Name == "ModeInput");
        Assert.True(width.IsEffectivelyVisible);
        Assert.False(percent.IsEffectivelyVisible);

        mode.SelectedIndex = (int)ResizeMode.Percentage;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new ResizeOptions(800, 800, ResizeMode.Percentage), app.ResizeSettings.Current);
        Assert.False(width.IsEffectivelyVisible);
        Assert.True(percent.IsEffectivelyVisible);

        window.UpdateLayout();
        percent.GetVisualDescendants().OfType<TextBox>().Single().Focus();
        Dispatcher.UIThread.RunJobs();
        Press(window, PhysicalKey.ArrowUp);
        Assert.Equal(55, app.ResizeSettings.Current.Percent);

        app.ResizeSettings.Update(new ResizeOptions(300, 200, ResizeMode.Stretch));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((int)ResizeMode.Stretch, mode.SelectedIndex);
        Assert.True(width.IsEffectivelyVisible);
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
