using System.Diagnostics.CodeAnalysis;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Imaging.Processors;
using Microsoft.Extensions.DependencyInjection;

namespace FlyerFlipper.Imaging.DependencyInjection;

public static class ImagingServiceCollectionExtensions
{
    public static IServiceCollection AddFlyerFlipperImaging(this IServiceCollection services)
    {
        services.AddSingleton<IImageLoader, SkiaImageLoader>();
        services.AddSingleton<IThumbnailService, SkiaThumbnailService>();
        services.AddSingleton<IImageEncoder, SkiaImageEncoder>();
        services.AddBuiltInProcessorTypes();
        return services;
    }

    /// <summary>
    /// The processor types that ship with the app (decision 32a). The Add menu lists types in registration order.
    /// </summary>
    public static IServiceCollection AddBuiltInProcessorTypes(this IServiceCollection services)
    {
        services.AddSingleton<IPaletteDetector, PaletteDetector>();
        services.AddSingleton<IPaletteAverager, PaletteAverager>();
        services.AddProcessorType<ChannelMapOptions, ChannelMapProcessor>(ProcessorTypeIds.ChannelMap, "Channels", static () => new());
        services.AddProcessorType<InvertOptions, InvertProcessor>(ProcessorTypeIds.Invert, "Invert", static () => new());
        services.AddProcessorType<GrayscaleOptions, GrayscaleProcessor>(ProcessorTypeIds.Grayscale, "Grayscale", static () => new());
        services.AddProcessorType<FlipOptions, FlipProcessor>(ProcessorTypeIds.Flip, "Flip", static () => new());
        services.AddProcessorType<RotateOptions, RotateProcessor>(ProcessorTypeIds.Rotate, "Rotate", static () => new());
        services.AddProcessorType<WarpOptions, WarpProcessor>(ProcessorTypeIds.Warp, "Warp", static () => new());
        services.AddProcessorType<ResizeOptions, ResizeProcessor>(ProcessorTypeIds.Resize, "Resize", static () => new());
        services.AddProcessorType<GrainOptions, GrainProcessor>(ProcessorTypeIds.Grain, "Grain", static () => new());
        services.AddProcessorType<GlitchBandsOptions, GlitchBandsProcessor>(ProcessorTypeIds.GlitchBands, "Glitch bands", static () => new());
        services.AddProcessorType<BlockDisplacementOptions, BlockDisplacementProcessor>(ProcessorTypeIds.BlockDisplacement, "Block displacement", static () => new());
        services.AddProcessorType<PaletteRemapOptions, PaletteRemapProcessor>(ProcessorTypeIds.PaletteRemap, "Palette remap", static () => new());
        return services;
    }

    /// <summary>
    /// The processors themselves aren't registered: each step makes its own, around that step's settings. Its constructor
    /// takes those settings, and any services it needs, which come from the container.
    /// </summary>
    private static void AddProcessorType<
        TOptions,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TProcessor>(
        this IServiceCollection services, string typeId, string displayName, Func<TOptions> defaults)
        where TOptions : class
        where TProcessor : class, IConfigurableImageProcessor
        => services.AddSingleton<IProcessorType>(sp => new ProcessorType<TOptions>(
            typeId, displayName, defaults, settings => ActivatorUtilities.CreateInstance<TProcessor>(sp, settings)));
}
