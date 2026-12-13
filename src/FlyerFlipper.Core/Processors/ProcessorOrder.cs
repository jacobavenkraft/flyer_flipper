namespace FlyerFlipper.Core.Processors;

/// <summary>
/// The default order of the built-in processors' steps (<see cref="Pipeline.IProcessorType.DefaultOrder"/>):
/// the order a fresh install's pipeline starts in. Spaced out so further types can slot in between.
/// </summary>
/// <remarks>
/// Only a starting point: the user can move the steps (decision 32e), and any order is legitimate.
/// Reordering produces genuinely different (and sometimes desirable) results.
/// <para>
/// Why this particular default: geometry before <see cref="Resize"/>, so that the resize box applies to
/// the final orientation rather than being undone by a later quarter turn swapping width and height.
/// <see cref="Flip"/> before <see cref="Rotate"/> because the two do not commute, and a default has to
/// pick one. <see cref="ChannelMap"/> before <see cref="Grayscale"/> so the two compose: rearranging
/// channels first changes which colours dominate the resulting luma, whereas after grayscale every
/// channel is already equal and moving them around would do nothing at all. <see cref="Invert"/> sits
/// between the two, so it inverts the channels the user chose and its result is what grayscale weighs.
/// <see cref="Warp"/> comes after the other geometry but before <see cref="Resize"/>, so its offsets
/// are measured in the image's own full-size pixels rather than in whatever the resize produced.
/// </para>
/// </remarks>
public static class ProcessorOrder
{
    public const int ChannelMap = 50;

    public const int Invert = 75;

    public const int Grayscale = 100;

    public const int Flip = 120;

    public const int Rotate = 150;

    public const int Warp = 170;

    public const int Resize = 200;
}
