using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.UI.Processors;

/// <summary>Grayscale has no options (decision 32c): its view only says what it does.</summary>
public sealed class GrayscaleControlProvider() : ProcessorControlProvider<GrayscaleOptions>(ProcessorTypeIds.Grayscale)
{
    protected override Control CreateControl(ProcessorSettings<GrayscaleOptions> settings)
        => new GrayscaleSettingsView();
}
