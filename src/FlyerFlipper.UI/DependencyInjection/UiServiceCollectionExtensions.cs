using Avalonia.Controls;
using Avalonia.Media.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Settings;
using FlyerFlipper.Core.Store;
using FlyerFlipper.UI.Imaging;
using FlyerFlipper.UI.Processors;
using FlyerFlipper.UI.Settings;
using FlyerFlipper.UI.ViewModels;
using FlyerFlipper.UI.ViewModels.Processors;
using FlyerFlipper.UI.Views;
using FlyerFlipper.UI.Views.Processors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.UI.DependencyInjection;

public static class UiServiceCollectionExtensions
{
    public static IServiceCollection AddFlyerFlipperUi(this IServiceCollection services)
    {
        // The store lives in Core but is closed over the UI's display image type.
        // Read from settings.json (its optional "thumbnails" section) when first needed, on its own: the store may be
        // created before or after the settings coordinator loads the file.
        services.AddSingleton(static sp => ImageStoreOptions.From(sp.GetRequiredService<ISettingsStore>().Load().Thumbnails));
        services.AddSingleton<IDisplayImageFactory<Bitmap>, AvaloniaBitmapFactory>();
        services.AddSingleton<IImageStore<Bitmap>, ImageStore<Bitmap>>();

        services.AddSingleton<IFolderPicker, StorageProviderFolderPicker>();
        services.AddSingleton<ISaveFilePicker, StorageProviderSaveFilePicker>();
        services.AddSingleton<IChoiceDialog, WindowChoiceDialog>();
        services.AddSingleton<ImageSourceViewModel>();
        services.AddSingleton<ThumbnailGridViewModel>();
        services.AddSingleton<SingleImageViewModel>();
        services.AddSingleton<PipelineListViewModel>();
        services.AddBuiltInProcessorControls();
        services.AddSingleton<SaveImageViewModel>();
        services.AddSingleton<IStatusMessages>(static sp => sp.GetRequiredService<SaveImageViewModel>());

        // Named presets (decision 32i).
        services.AddSingleton<IPresetNameDialog, WindowPresetNameDialog>();
        services.AddSingleton<PresetsViewModel>();

        // Export All (decision 28g): a fresh view model per dialog.
        services.AddTransient<ExportViewModel>();
        services.AddSingleton<IExportDialog>(static sp => new WindowExportDialog(() => sp.GetRequiredService<ExportViewModel>()));

        // Settings persistence (decision 16).
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<WindowPlacementTracker>();
        services.AddSingleton<IWindowPlacementSource>(static sp => sp.GetRequiredService<WindowPlacementTracker>());
        services.AddSingleton<SettingsCoordinator>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainWindow>();
        return services;
    }

    /// <summary>
    /// The settings-control provider of each built-in processor type (decision 32a). The order doesn't matter: they are
    /// looked up by type id. A type without one can't be added from the Add menu.
    /// </summary>
    public static IServiceCollection AddBuiltInProcessorControls(this IServiceCollection services)
    {
        services.AddProcessorControl<ChannelMapOptions>(ProcessorTypeIds.ChannelMap, static s => new ChannelMapSettingsView { DataContext = new ChannelMapSettingsViewModel(s) });
        services.AddProcessorControl<InvertOptions>(ProcessorTypeIds.Invert, static _ => new InvertSettingsView());
        services.AddProcessorControl<GrayscaleOptions>(ProcessorTypeIds.Grayscale, static _ => new GrayscaleSettingsView());
        services.AddProcessorControl<FlipOptions>(ProcessorTypeIds.Flip, static s => new FlipSettingsView { DataContext = new FlipSettingsViewModel(s) });
        services.AddProcessorControl<RotateOptions>(ProcessorTypeIds.Rotate, static s => new RotateSettingsView { DataContext = new RotateSettingsViewModel(s) });
        services.AddProcessorControl<WarpOptions>(ProcessorTypeIds.Warp, static s => new WarpSettingsView { DataContext = new WarpSettingsViewModel(s) });
        services.AddProcessorControl<ResizeOptions>(ProcessorTypeIds.Resize, static s => new ResizeSettingsView { DataContext = new ResizeSettingsViewModel(s) });
        services.AddProcessorControl<GrainOptions>(ProcessorTypeIds.Grain, static s => new GrainSettingsView { DataContext = new GrainSettingsViewModel(s) });
        services.AddProcessorControl<GlitchBandsOptions>(ProcessorTypeIds.GlitchBands, static s => new GlitchBandsSettingsView { DataContext = new GlitchBandsSettingsViewModel(s) });
        services.AddProcessorControl<BlockDisplacementOptions>(ProcessorTypeIds.BlockDisplacement, static s => new BlockDisplacementSettingsView { DataContext = new BlockDisplacementSettingsViewModel(s) });
        services.AddProcessorControl<PaletteRemapOptions>(ProcessorTypeIds.PaletteRemap, static sp =>
        {
            var currentImage = sp.GetRequiredService<ICurrentImagePalette>();
            var detector = sp.GetRequiredService<IPaletteDetector>();
            return s => new PaletteRemapSettingsView { DataContext = new PaletteRemapSettingsViewModel(s, currentImage, detector) };
        });
        return services;
    }

    private static void AddProcessorControl<TOptions>(
        this IServiceCollection services, string typeId, Func<ProcessorSettings<TOptions>, Control> create)
        where TOptions : class
        => services.AddProcessorControl<TOptions>(typeId, _ => create);

    /// <summary>For a control that needs a service: <paramref name="resolve"/> gets it and passes it on.</summary>
    private static void AddProcessorControl<TOptions>(
        this IServiceCollection services, string typeId, Func<IServiceProvider, Func<ProcessorSettings<TOptions>, Control>> resolve)
        where TOptions : class
        => services.AddSingleton<IProcessorControlProvider>(sp => new ProcessorControlProvider<TOptions>(typeId, resolve(sp)));
}
