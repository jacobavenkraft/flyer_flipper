using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>The processor types that ship with the app (decision 32a), for the composition root and tests.</summary>
public static class BuiltInProcessorTypes
{
    /// <summary>New type objects, in the order the Add menu lists them.</summary>
    public static IReadOnlyList<IProcessorType> Create() =>
    [
        new ProcessorType<ChannelMapOptions>(
            ProcessorTypeIds.ChannelMap, "Channels", static () => new ChannelMapOptions(), static s => new ChannelMapProcessor(s)),
        new ProcessorType<InvertOptions>(
            ProcessorTypeIds.Invert, "Invert", static () => new InvertOptions(), static s => new InvertProcessor(s)),
        new ProcessorType<GrayscaleOptions>(
            ProcessorTypeIds.Grayscale, "Grayscale", static () => new GrayscaleOptions(), static s => new GrayscaleProcessor(s)),
        new ProcessorType<FlipOptions>(
            ProcessorTypeIds.Flip, "Flip", static () => new FlipOptions(), static s => new FlipProcessor(s)),
        new ProcessorType<RotateOptions>(
            ProcessorTypeIds.Rotate, "Rotate", static () => new RotateOptions(), static s => new RotateProcessor(s)),
        new ProcessorType<WarpOptions>(
            ProcessorTypeIds.Warp, "Warp", static () => new WarpOptions(), static s => new WarpProcessor(s)),
        new ProcessorType<ResizeOptions>(
            ProcessorTypeIds.Resize, "Resize", static () => new ResizeOptions(), static s => new ResizeProcessor(s)),
        new ProcessorType<GrainOptions>(
            ProcessorTypeIds.Grain, "Grain", static () => new GrainOptions(), static s => new GrainProcessor(s)),
    ];
}
