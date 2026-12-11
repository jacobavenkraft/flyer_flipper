using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.ViewModels.Processors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.UI.Processors;

public sealed class FlipControlProvider() : ProcessorControlProvider<FlipOptions>(ProcessorTypeIds.Flip)
{
    protected override Control CreateControl(ProcessorSettings<FlipOptions> settings)
        => new FlipSettingsView { DataContext = new FlipSettingsViewModel(settings) };
}
