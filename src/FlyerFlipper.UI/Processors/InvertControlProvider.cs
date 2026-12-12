using Avalonia.Controls;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.UI.Processors;

/// <summary>Invert has no options (decision 32c): its view only says what it does.</summary>
public sealed class InvertControlProvider() : ProcessorControlProvider<InvertOptions>(ProcessorTypeIds.Invert)
{
    protected override Control CreateControl(ProcessorSettings<InvertOptions> settings)
        => new InvertSettingsView();
}
