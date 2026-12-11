using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.ViewModels.Processors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.UI.Processors;

public sealed class InvertControlProvider() : ProcessorControlProvider<InvertOptions>(ProcessorTypeIds.Invert)
{
    protected override Control CreateControl(ProcessorSettings<InvertOptions> settings)
        => new InvertSettingsView { DataContext = new InvertSettingsViewModel(settings) };
}
