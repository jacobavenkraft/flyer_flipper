namespace FlyerFlipper.Core.Processors;

/// <summary>
/// The stable ids of the built-in processor types (decision 32a). They name a step's type in the settings
/// file, and before version 2 keyed each processor's settings, so they must never change.
/// </summary>
public static class ProcessorTypeIds
{
    public const string ChannelMap = "flyerflipper.channelmap";

    public const string Invert = "flyerflipper.invert";

    public const string Grayscale = "flyerflipper.grayscale";

    public const string Flip = "flyerflipper.flip";

    public const string Rotate = "flyerflipper.rotate";

    public const string Warp = "flyerflipper.warp";

    public const string Resize = "flyerflipper.resize";

    public const string Grain = "flyerflipper.grain";

    public const string GlitchBands = "flyerflipper.glitchbands";

    public const string BlockDisplacement = "flyerflipper.blockdisplacement";

    public const string PaletteRemap = "flyerflipper.paletteremap";
}
