using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.ViewModels.Processors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.UI.Processors;

public sealed class RotateControlProvider() : ProcessorControlProvider<RotateOptions>(ProcessorTypeIds.Rotate)
{
    protected override Control CreateControl(ProcessorSettings<RotateOptions> settings)
        => new RotateSettingsView { DataContext = new RotateSettingsViewModel(settings) };
}
