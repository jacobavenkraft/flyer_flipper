using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.ViewModels.Processors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.UI.Processors;

public sealed class WarpControlProvider() : ProcessorControlProvider<WarpOptions>(ProcessorTypeIds.Warp)
{
    protected override Control CreateControl(ProcessorSettings<WarpOptions> settings)
        => new WarpSettingsView { DataContext = new WarpSettingsViewModel(settings) };
}
