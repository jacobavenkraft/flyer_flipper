using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.ViewModels.Processors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.UI.Processors;

public sealed class GrayscaleControlProvider() : ProcessorControlProvider<GrayscaleOptions>(ProcessorTypeIds.Grayscale)
{
    protected override Control CreateControl(ProcessorSettings<GrayscaleOptions> settings)
        => new GrayscaleSettingsView { DataContext = new GrayscaleSettingsViewModel(settings) };
}
