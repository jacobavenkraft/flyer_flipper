using Avalonia;
using FlyerFlipper.Core.Appearance;
using FlyerFlipper.Core.Application;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Presets;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Core.Viewport;
using FlyerFlipper.Imaging.DependencyInjection;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Infrastructure.DependencyInjection;
using FlyerFlipper.UI.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FlyerFlipper.App;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        builder.Services.AddSingleton<ILayoutModeService, LayoutModeService>();
        builder.Services.AddSingleton<ControlsPanelSizes>();
        builder.Services.AddSingleton<ThemePreference>();
        builder.Services.AddSingleton<IImageCatalog, ImageCatalog>();
        builder.Services.AddSingleton<IViewportModeService, ViewportModeService>();
        builder.Services.AddSingleton<IProcessedImageWriter, ProcessedImageWriter>();
        builder.Services.AddSingleton<IImageExporter, ImageExporter>();
        builder.Services.AddSingleton<ExportPreferences>();
        builder.Services.AddSingleton<IApplicationShutdown, AvaloniaApplicationShutdown>();
        // Optional "--settings-path <file>" (e.g. for testing without touching the real per-user settings).
        builder.Services.AddFlyerFlipperInfrastructure(builder.Configuration["settings-path"]);
        builder.Services.AddFlyerFlipperImaging();
        builder.Services.AddFlyerFlipperUi();

        // The pipeline is a list of steps (decision 32a): the processor types (registered by AddFlyerFlipperImaging) make
        // each step's processor and settings, and AddFlyerFlipperUi registers their settings-control providers. Plain
        // IImageProcessors are fixed stages run after the steps.
        builder.Services.AddSingleton(static sp => new PipelineSteps(sp.GetServices<IProcessorType>(), DefaultPipeline.TypeIds));
        builder.Services.AddSingleton<PipelinePresets>();
        builder.Services.AddSingleton<IImagePaletteReaders, ImagePaletteReaders>();
        builder.Services.AddSingleton<ICurrentImagePalette, CurrentImagePalette>();
        builder.Services.AddSingleton<IFolderPalette, FolderPalette>();
        builder.Services.AddSingleton<IImageProcessingPipeline>(static sp => new ImageProcessingPipeline(
            sp.GetRequiredService<PipelineSteps>(), sp.GetServices<IImageProcessor>()));

#if DEBUG
        builder.Services.AddSingleton<IImageProcessor, DiagnosticLoggingProcessor>();
#endif

        using var host = builder.Build();
        App.Services = host.Services;

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
