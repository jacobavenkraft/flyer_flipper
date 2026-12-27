using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.ViewModels.Processors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.UI.Processors;

public sealed class GlitchBandsControlProvider() : ProcessorControlProvider<GlitchBandsOptions>(ProcessorTypeIds.GlitchBands)
{
    protected override Control CreateControl(ProcessorSettings<GlitchBandsOptions> settings)
        => new GlitchBandsSettingsView { DataContext = new GlitchBandsSettingsViewModel(settings) };
}
