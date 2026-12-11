using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.ViewModels.Processors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.UI.Processors;

public sealed class ChannelMapControlProvider() : ProcessorControlProvider<ChannelMapOptions>(ProcessorTypeIds.ChannelMap)
{
    protected override Control CreateControl(ProcessorSettings<ChannelMapOptions> settings)
        => new ChannelMapSettingsView { DataContext = new ChannelMapSettingsViewModel(settings) };
}
