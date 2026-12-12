using Avalonia;
using Avalonia.Controls;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Imaging.Processors;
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

    private static PipelineSteps Steps() => new(BuiltInProcessorTypes.Create());

    private static IProcessorControlProvider[] TypeOnlyProviders()
        => [.. BuiltInProcessorTypes.Create().Select(t => new TypeOnlyProvider(t.TypeId))];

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
}
