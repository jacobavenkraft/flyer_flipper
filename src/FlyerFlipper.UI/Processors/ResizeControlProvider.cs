using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.ViewModels.Processors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.UI.Processors;

public sealed class ResizeControlProvider() : ProcessorControlProvider<ResizeOptions>(ProcessorTypeIds.Resize)
{
    protected override Control CreateControl(ProcessorSettings<ResizeOptions> settings)
        => new ResizeSettingsView { DataContext = new ResizeSettingsViewModel(settings) };
}
