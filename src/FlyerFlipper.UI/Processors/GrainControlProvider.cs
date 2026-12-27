using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.ViewModels.Processors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.UI.Processors;

public sealed class GrainControlProvider() : ProcessorControlProvider<GrainOptions>(ProcessorTypeIds.Grain)
{
    protected override Control CreateControl(ProcessorSettings<GrainOptions> settings)
        => new GrainSettingsView { DataContext = new GrainSettingsViewModel(settings) };
}
