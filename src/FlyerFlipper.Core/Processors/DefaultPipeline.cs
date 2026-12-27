namespace FlyerFlipper.Core.Processors;

/// <summary>
/// The pipeline a fresh install starts with: these types, one step each, in this order, all off
/// (decision 35b). The one place that says so; a type knows nothing of where it sits, or whether it does.
/// </summary>
/// <remarks>
/// Only a starting point: the user can add, remove and move steps (decision 32), and any order is
/// legitimate. Reordering produces genuinely different (and sometimes desirable) results.
/// <para>
/// Not every built-in type is here. The rest are offered in the Add menu, which keeps the starting list, and
/// with it the controls panel, short: in the vertical layout each step in the list takes room from the images.
/// </para>
/// <para>
/// Why this particular order: geometry before Resize, so that the resize box applies to the final
/// orientation rather than being undone by a later quarter turn swapping width and height. Flip before
/// Rotate because the two do not commute, and a default has to pick one. Channels before Grayscale so the
/// two compose: rearranging channels first changes which colours dominate the resulting luma, whereas after
/// grayscale every channel is already equal and moving them around would do nothing at all. Invert sits
/// between the two, so it inverts the channels the user chose and its result is what grayscale weighs. Warp
/// comes after the other geometry but before Resize, so its offsets are measured in the image's own
/// full-size pixels rather than in whatever the resize produced.
/// </para>
/// </remarks>
public static class DefaultPipeline
{
    public static IReadOnlyList<string> TypeIds { get; } =
    [
        ProcessorTypeIds.ChannelMap,
        ProcessorTypeIds.Invert,
        ProcessorTypeIds.Grayscale,
        ProcessorTypeIds.Flip,
        ProcessorTypeIds.Rotate,
        ProcessorTypeIds.Warp,
        ProcessorTypeIds.Resize,
    ];
}
