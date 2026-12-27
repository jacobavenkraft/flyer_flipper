using Avalonia;
using Avalonia.Controls;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Settings;
using FlyerFlipper.Tests.TestSupport;
using FlyerFlipper.UI.Processors;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.Tests.ViewModels;

/// <summary>One row per pipeline step with its on/off, selected by step id (decision 32d, 32g).</summary>
public class PipelineListViewModelTests
{
    private sealed class TypeOnlyProvider(string typeId) : IProcessorControlProvider
    {
        public string TypeId => typeId;

        public Control CreateControl(IProcessorSettings settings) => throw new NotSupportedException("Not needed without a window.");
    }

    private static PipelineSteps Steps() => new(RegisteredProcessorTypes.Create(), DefaultPipeline.TypeIds);

    private static IProcessorControlProvider[] TypeOnlyProviders()
        => [.. RegisteredProcessorTypes.Create().Select(t => new TypeOnlyProvider(t.TypeId))];

    [Fact]
    public void StepsWithoutAProvider_OrUnavailable_GetNoRow()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, [new TypeOnlyProvider(ProcessorTypeIds.Warp)], new LayoutModeService());

        // Making the rows does not make their settings controls (the provider would throw).
        Assert.True(list.HasItems);
        Assert.Equal("Warp", list.SelectedName);
        Assert.False(list.SelectByName("Resize"));

        steps.Load([new(Guid.NewGuid(), "someplugin.sepia", true, default)]);
        Assert.False(list.HasItems);
        Assert.Null(list.SelectedItem);
        Assert.Null(list.SelectedStepId);
    }

    [Fact]
    public void ReloadingTheSteps_KeepsTheSelectedStep_WhereverItMoved()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        var warp = steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Warp);
        Assert.True(list.SelectStep(warp.Id));

        steps.Load([.. steps.Capture().Reverse()]);

        Assert.Equal(warp.Id, list.SelectedStepId);
        Assert.Equal(1, list.SelectedIndex); // second from the front once reversed
    }

    [Fact]
    public void ReloadingWithoutTheSelectedStep_SelectsTheFirst_AndSaysTheSelectionChanged()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        list.SelectedIndex = 0;
        var changed = new List<string?>();
        list.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        steps.LoadLegacy(null); // new ids; the index stays 0

        Assert.Equal(0, list.SelectedIndex);
        Assert.Equal(steps.Steps[0].Id, list.SelectedStepId);
        Assert.Contains(nameof(PipelineListViewModel.SelectedItem), changed);
        Assert.Contains(nameof(PipelineListViewModel.SelectedStepId), changed);
    }

    [Fact]
    public void ARowsCheckbox_IsItsStepsOnOff_BothWays()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        var row = list.Items.Single(i => i.Name == "Flip");
        var step = steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Flip);
        var notified = 0;
        row.PropertyChanged += (_, e) => notified += e.PropertyName == nameof(PipelineStepItem.IsEnabled) ? 1 : 0;

        row.IsEnabled = true;
        Assert.True(step.IsEnabled);

        step.IsEnabled = false; // changed elsewhere
        Assert.False(row.IsEnabled);
        Assert.Equal(2, notified);
    }

    [Fact]
    public void ToggleSelected_TurnsTheSelectedStepOnAndOff()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        Assert.True(list.SelectByName("Rotate"));
        var rotate = steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Rotate);

        list.ToggleSelectedCommand.Execute(null);
        Assert.True(rotate.IsEnabled);

        list.ToggleSelectedCommand.Execute(null);
        Assert.False(rotate.IsEnabled);
        Assert.All(steps.Steps, s => Assert.False(s.IsEnabled));
    }

    [Fact]
    public void TheListSitsLeftOfTheSettings_InTheVerticalLayout_AndAboveThem_InTheHorizontal()
    {
        using var steps = Steps();
        var layout = new LayoutModeService();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), layout);
        var changed = new List<string?>();
        list.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Assert.Equal(LayoutOrientation.Vertical, layout.Orientation);
        Assert.Equal((Dock.Left, new Thickness(0, 0, 16, 0)), (list.ListDock, list.ListMargin));

        layout.SetOrientation(LayoutOrientation.Horizontal);

        Assert.Equal((Dock.Top, new Thickness(0, 0, 0, 12)), (list.ListDock, list.ListMargin));
        Assert.Equal([nameof(PipelineListViewModel.ListDock), nameof(PipelineListViewModel.ListMargin)], changed);
    }

    [Fact]
    public void Dispose_StopsFollowingTheStepsAndTheLayout()
    {
        using var steps = Steps();
        var layout = new LayoutModeService();
        var list = new PipelineListViewModel(steps, TypeOnlyProviders(), layout);
        var row = list.Items[0];
        var notified = 0;
        list.PropertyChanged += (_, _) => notified++;
        row.PropertyChanged += (_, _) => notified++;

        list.Dispose();
        steps.Steps[0].IsEnabled = true;
        layout.Toggle();
        steps.LoadLegacy(null);

        Assert.Equal(0, notified);
    }

    // ---- Moving (Slice 18c) ----------------------------------------------------------------------

    private static string[] Names(PipelineListViewModel list) => [.. list.Items.Select(i => i.Name)];

    [Fact]
    public void MoveUpAndDown_MoveTheSelectedStep_AndItStaysSelected()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Rotate", "Warp", "Resize"], Names(list));
        Assert.True(list.SelectByName("Resize"));
        var resize = list.SelectedItem;

        list.MoveUpCommand.Execute(null);
        list.MoveUpCommand.Execute(null);

        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Resize", "Rotate", "Warp"], Names(list));
        Assert.Equal("Resize", list.SelectedName);
        Assert.Equal(4, list.SelectedIndex);
        Assert.Same(resize, list.SelectedItem); // the same row, so its settings control is kept
        Assert.Equal(list.Items.Select(i => i.StepId), steps.Steps.Select(s => s.Id));

        list.MoveDownCommand.Execute(null);

        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Rotate", "Resize", "Warp"], Names(list));
        Assert.Equal(5, list.SelectedIndex);
    }

    [Fact]
    public void TheFirstRowCannotMoveUp_AndTheLastCannotMoveDown()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        var canChanged = 0;
        list.MoveUpCommand.CanExecuteChanged += (_, _) => canChanged++;

        list.SelectedIndex = 0;
        Assert.False(list.MoveUpCommand.CanExecute(null));
        Assert.True(list.MoveDownCommand.CanExecute(null));

        list.SelectedIndex = list.Items.Count - 1;
        Assert.True(list.MoveUpCommand.CanExecute(null));
        Assert.False(list.MoveDownCommand.CanExecute(null));
        Assert.True(canChanged > 0);

        // Moving the second row up makes it the first: it can go no higher.
        list.SelectedIndex = 1;
        list.MoveUpCommand.Execute(null);
        Assert.Equal(0, list.SelectedIndex);
        Assert.False(list.MoveUpCommand.CanExecute(null));
    }

    [Fact]
    public void AStepWithoutARow_IsSkippedOver_SoOnePressPassesOneRow()
    {
        using var steps = Steps();
        var sepia = new PipelineStepSettings(Guid.NewGuid(), "someplugin.sepia", true, default);
        steps.Load([steps.Capture()[0], sepia, .. steps.Capture().Skip(1)]); // Channels, (sepia), Invert, ...
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        Assert.True(list.SelectByName("Invert"));

        list.MoveUpCommand.Execute(null);

        Assert.Equal(["Invert", "Channels"], Names(list)[..2]);
        Assert.Equal(
            [ProcessorTypeIds.Invert, ProcessorTypeIds.ChannelMap, "someplugin.sepia"],
            steps.Steps.Take(3).Select(s => s.TypeId));

        list.MoveDownCommand.Execute(null);

        Assert.Equal(["Channels", "Invert"], Names(list)[..2]);
        Assert.Equal(
            [ProcessorTypeIds.ChannelMap, ProcessorTypeIds.Invert, "someplugin.sepia"],
            steps.Steps.Take(3).Select(s => s.TypeId));
    }

    // ---- Drag and drop (Slice 18f) ----------------------------------------------------------------

    [Fact]
    public void MoveRow_PutsTheRowAtTheGivenRow_EitherWay_AndSelectsIt()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());

        Assert.True(list.MoveRow(1, 4)); // Invert down, to where Rotate was
        Assert.Equal(["Channels", "Grayscale", "Flip", "Rotate", "Invert", "Warp", "Resize"], Names(list));
        Assert.Equal("Invert", list.SelectedName);

        Assert.True(list.MoveRow(6, 0)); // Resize to the top
        Assert.Equal(["Resize", "Channels", "Grayscale", "Flip", "Rotate", "Invert", "Warp"], Names(list));
        Assert.Equal("Resize", list.SelectedName);
    }

    [Theory]
    [InlineData(2, 2)]
    [InlineData(-1, 0)]
    [InlineData(0, 7)]
    public void MoveRow_ToItsOwnPlace_OrOutOfRange_ChangesNothing(int from, int to)
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        var changes = 0;
        steps.StepsChanged += (_, _) => changes++;

        Assert.False(list.MoveRow(from, to));
        Assert.Equal(0, changes);
    }

    [Fact]
    public void MoveRow_DoesNothingWhileARowIsBeingRenamed()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        list.Items[3].BeginRename();

        Assert.False(list.MoveRow(0, 5));
        Assert.Equal("Channels", Names(list)[0]);
    }

    [Fact]
    public void MoveRow_SkipsOverAStepWithoutARow()
    {
        using var steps = Steps();
        var sepia = new PipelineStepSettings(Guid.NewGuid(), "someplugin.sepia", true, default);
        steps.Load([steps.Capture()[0], sepia, .. steps.Capture().Skip(1)]); // Channels, (sepia), Invert, ...
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());

        Assert.True(list.MoveRow(1, 0)); // Invert above Channels

        Assert.Equal(
            [ProcessorTypeIds.Invert, ProcessorTypeIds.ChannelMap, "someplugin.sepia"],
            steps.Steps.Take(3).Select(s => s.TypeId));
    }

    [Fact]
    public void ReloadingTheSteps_StillMakesNewRows()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        var before = list.Items.ToArray();

        steps.LoadLegacy(null); // new steps

        Assert.All(list.Items, i => Assert.DoesNotContain(i, before));
    }

    // ---- Add, duplicate, remove, rename (Slice 18d) ----------------------------------------------

    [Fact]
    public void TheAddMenu_ListsEveryTypeWithASettingsView_InRegistrationOrder()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, [new TypeOnlyProvider(ProcessorTypeIds.Warp), new TypeOnlyProvider(ProcessorTypeIds.Flip)], new LayoutModeService());

        Assert.Equal(["Flip", "Warp"], list.AddOptions.Select(o => o.Name));
    }

    [Fact]
    public void Adding_PutsTheStepAfterTheSelectedOne_AndSelectsIt()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        Assert.True(list.SelectByName("Flip"));

        list.AddOptions.Single(o => o.Name == "Warp").Command.Execute(null);

        Assert.Equal(["Channels", "Invert", "Grayscale", "Flip", "Warp 2", "Rotate", "Warp", "Resize"], Names(list));
        Assert.Equal("Warp 2", list.SelectedName);
        Assert.True(list.SelectedItem!.IsEnabled);
    }

    [Fact]
    public void Adding_ToAnEmptyList_GivesItsFirstRow()
    {
        using var steps = Steps();
        steps.Load([]);
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        Assert.False(list.HasItems);
        Assert.False(list.RemoveSelectedCommand.CanExecute(null));

        list.AddStep(ProcessorTypeIds.Grayscale);

        Assert.True(list.HasItems);
        Assert.Equal(["Grayscale"], Names(list));
        Assert.Equal(0, list.SelectedIndex);
        Assert.True(list.RemoveSelectedCommand.CanExecute(null));
    }

    [Fact]
    public void Duplicating_PutsTheCopyBelow_AndSelectsIt()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        Assert.True(list.SelectByName("Rotate"));

        list.DuplicateSelectedCommand.Execute(null);

        Assert.Equal(["Rotate", "Rotate 2", "Warp"], Names(list)[4..7]);
        Assert.Equal(5, list.SelectedIndex);
        Assert.Equal("Rotate 2", list.SelectedName);
    }

    [Fact]
    public void Removing_SelectsTheRowThatTakesItsPlace_OrTheNewLastRow()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        Assert.True(list.SelectByName("Flip"));
        var flip = list.SelectedItem!;

        list.RemoveSelectedCommand.Execute(null);

        Assert.DoesNotContain("Flip", Names(list));
        Assert.Equal("Rotate", list.SelectedName); // the next row
        Assert.Equal(3, list.SelectedIndex);

        list.SelectedIndex = list.Items.Count - 1;
        list.RemoveSelectedCommand.Execute(null);
        Assert.Equal("Warp", list.SelectedName); // nothing below: the row above

        // A removed row lets go of its step.
        var notified = 0;
        flip.PropertyChanged += (_, _) => notified++;
        flip.Step.IsEnabled = true;
        Assert.Equal(0, notified);
    }

    [Fact]
    public void RemovingEveryStep_LeavesAnEmptyList_WithNothingToActOn()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());

        while (list.HasItems)
        {
            list.RemoveSelectedCommand.Execute(null);
        }

        Assert.Empty(steps.Steps);
        Assert.Null(list.SelectedItem);
        Assert.False(list.RemoveSelectedCommand.CanExecute(null));
        Assert.False(list.DuplicateSelectedCommand.CanExecute(null));
        Assert.False(list.RenameSelectedCommand.CanExecute(null));
        Assert.False(list.MoveUpCommand.CanExecute(null));
        Assert.False(list.MoveDownCommand.CanExecute(null));
    }

    [Fact]
    public void Renaming_ShowsTheEditBoxWithTheName_AndCommitGivesTheStepTheTypedName()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        Assert.True(list.SelectByName("Warp"));
        var row = list.SelectedItem!;
        var names = 0;
        row.PropertyChanged += (_, e) => names += e.PropertyName == nameof(PipelineStepItem.Name) ? 1 : 0;

        list.RenameSelectedCommand.Execute(null);
        Assert.True(row.IsEditing);
        Assert.Equal("Warp", row.EditName);

        row.EditName = "Ripple";
        row.CommitRename();

        Assert.False(row.IsEditing);
        Assert.Equal("Ripple", row.Name);
        Assert.Equal("Ripple", row.Step.Label);
        Assert.Equal(1, names);

        row.CommitRename(); // not editing: nothing to do
        Assert.Equal(1, names);
    }

    [Fact]
    public void CancellingARename_KeepsTheName()
    {
        using var steps = Steps();
        using var list = new PipelineListViewModel(steps, TypeOnlyProviders(), new LayoutModeService());
        var row = list.Items[0];

        row.BeginRename();
        row.EditName = "Something else";
        row.CancelRename();

        Assert.False(row.IsEditing);
        Assert.Equal("Channels", row.Name);
        Assert.Null(row.Step.Label);
    }
}
