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
        services.AddProcessorType<ChannelMapOptions>(ProcessorTypeIds.ChannelMap, "Channels", static () => new(), static s => new ChannelMapProcessor(s));
        services.AddProcessorType<InvertOptions>(ProcessorTypeIds.Invert, "Invert", static () => new(), static s => new InvertProcessor(s));
        services.AddProcessorType<GrayscaleOptions>(ProcessorTypeIds.Grayscale, "Grayscale", static () => new(), static s => new GrayscaleProcessor(s));
        services.AddProcessorType<FlipOptions>(ProcessorTypeIds.Flip, "Flip", static () => new(), static s => new FlipProcessor(s));
        services.AddProcessorType<RotateOptions>(ProcessorTypeIds.Rotate, "Rotate", static () => new(), static s => new RotateProcessor(s));
        services.AddProcessorType<WarpOptions>(ProcessorTypeIds.Warp, "Warp", static () => new(), static s => new WarpProcessor(s));
        services.AddProcessorType<ResizeOptions>(ProcessorTypeIds.Resize, "Resize", static () => new(), static s => new ResizeProcessor(s));
        services.AddProcessorType<GrainOptions>(ProcessorTypeIds.Grain, "Grain", static () => new(), static s => new GrainProcessor(s));
        services.AddProcessorType<GlitchBandsOptions>(ProcessorTypeIds.GlitchBands, "Glitch bands", static () => new(), static s => new GlitchBandsProcessor(s));
        services.AddProcessorType<BlockDisplacementOptions>(ProcessorTypeIds.BlockDisplacement, "Block displacement", static () => new(), static s => new BlockDisplacementProcessor(s));
        services.AddProcessorType<PaletteRemapOptions>(ProcessorTypeIds.PaletteRemap, "Palette remap", static () => new(), static sp =>
        {
            var detector = sp.GetRequiredService<IPaletteDetector>();
            return s => new PaletteRemapProcessor(s, detector);
        });
        return services;
    }

    // The processors themselves aren't registered: each step makes its own, around that step's settings.
    private static void AddProcessorType<TOptions>(
        this IServiceCollection services,
        string typeId,
        string displayName,
        Func<TOptions> defaults,
        Func<ProcessorSettings<TOptions>, IConfigurableImageProcessor> create)
        where TOptions : class
        => services.AddProcessorType(typeId, displayName, defaults, _ => create);

    /// <summary>For a processor that needs a service: <paramref name="resolve"/> gets it and passes it on.</summary>
    private static void AddProcessorType<TOptions>(
        this IServiceCollection services,
        string typeId,
        string displayName,
        Func<TOptions> defaults,
        Func<IServiceProvider, Func<ProcessorSettings<TOptions>, IConfigurableImageProcessor>> resolve)
        where TOptions : class
        => services.AddSingleton<IProcessorType>(sp => new ProcessorType<TOptions>(typeId, displayName, defaults, resolve(sp)));
}
