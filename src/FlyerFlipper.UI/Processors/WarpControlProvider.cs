using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.ViewModels.Processors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.UI.Processors;

public sealed class WarpControlProvider(ProcessorSettings<WarpOptions> settings) : IProcessorControlProvider
{
    public string Header => "Warp";

    public int Order => ProcessorOrder.Warp;

    public Control CreateControl()
        => new WarpSettingsView { DataContext = new WarpSettingsViewModel(settings) };
}
