using FlyerFlipper.Core.Imaging;

namespace FlyerFlipper.Core.Processors;

/// <summary>Finds an image's main colours, and which of them are "the same" as colours the user listed (Slice 24c).</summary>
public interface IPaletteDetector
{
    /// <summary>
    /// The image's main colours, most prominent first. Shades, tints and blends of a colour count as that colour, and
    /// colours that cover very little are left out. Empty only when there is nothing to see. Thread-safe.
    /// </summary>
    IReadOnlyList<RgbColor> Detect(ImageBuffer image);

    /// <summary>
    /// For each listed colour, the index of the detected colour it stands for, or -1. That is the closest one of a
    /// similar hue, or for black, greys and white, of similar brightness. No detected colour is given out twice.
    /// </summary>
    IReadOnlyList<int> Match(IReadOnlyList<RgbColor> listed, IReadOnlyList<RgbColor> detected);
}
