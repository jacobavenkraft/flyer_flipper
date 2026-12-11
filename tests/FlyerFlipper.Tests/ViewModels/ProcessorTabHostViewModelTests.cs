using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.UI.Processors;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.Tests.ViewModels;

/// <summary>One tab per pipeline step, selected by step id (decision 32g).</summary>
public class ProcessorTabHostViewModelTests
{
    private sealed class TypeOnlyProvider(string typeId) : IProcessorControlProvider
    {
        public string TypeId => typeId;

        public Control CreateControl(IProcessorSettings settings) => throw new NotSupportedException("Not needed without a window.");
    }

    private static PipelineSteps Steps() => new(BuiltInProcessorTypes.Create());

    [Fact]
    public void StepsWithoutAProvider_OrUnavailable_GetNoTab()
    {
        using var steps = Steps();
        using var host = new ProcessorTabHostViewModel(steps, [new TypeOnlyProvider(ProcessorTypeIds.Warp)]);

        Assert.True(host.HasTabs);
        Assert.Equal("Warp", host.SelectedHeader);
        Assert.False(host.SelectTab("Resize"));

        steps.Load([new(Guid.NewGuid(), "someplugin.sepia", default)]);
        Assert.False(host.HasTabs);
        Assert.Null(host.SelectedStepId);
    }

    [Fact]
    public void ReloadingTheSteps_KeepsTheSelectedStep_WhereverItMoved()
    {
        using var steps = Steps();
        using var host = new ProcessorTabHostViewModel(steps, BuiltInProcessorControls.Create());
        var warp = steps.Steps.Single(s => s.TypeId == ProcessorTypeIds.Warp);
        Assert.True(host.SelectStep(warp.Id));

        steps.Load([.. steps.Capture().Reverse()]);

        Assert.Equal(warp.Id, host.SelectedStepId);
        Assert.Equal(1, host.SelectedIndex); // second from the front once reversed
    }

    [Fact]
    public void ReloadingWithoutTheSelectedStep_SelectsTheFirst()
    {
        using var steps = Steps();
        using var host = new ProcessorTabHostViewModel(steps, BuiltInProcessorControls.Create());
        host.SelectedIndex = 3;

        steps.LoadLegacy(null); // new ids

        Assert.Equal(0, host.SelectedIndex);
        Assert.Equal(steps.Steps[0].Id, host.SelectedStepId);
    }
}
