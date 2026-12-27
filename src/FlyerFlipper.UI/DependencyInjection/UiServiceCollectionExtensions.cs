using Avalonia.Media.Imaging;
using FlyerFlipper.Core.Settings;
using FlyerFlipper.Core.Store;
using FlyerFlipper.UI.Imaging;
using FlyerFlipper.UI.Processors;
using FlyerFlipper.UI.Settings;
using FlyerFlipper.UI.ViewModels;
using FlyerFlipper.UI.Views;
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
        services.AddSingleton<IProcessorControlProvider, ChannelMapControlProvider>();
        services.AddSingleton<IProcessorControlProvider, InvertControlProvider>();
        services.AddSingleton<IProcessorControlProvider, GrayscaleControlProvider>();
        services.AddSingleton<IProcessorControlProvider, FlipControlProvider>();
        services.AddSingleton<IProcessorControlProvider, RotateControlProvider>();
        services.AddSingleton<IProcessorControlProvider, WarpControlProvider>();
        services.AddSingleton<IProcessorControlProvider, ResizeControlProvider>();
        services.AddSingleton<IProcessorControlProvider, GrainControlProvider>();
        services.AddSingleton<IProcessorControlProvider, GlitchBandsControlProvider>();
        return services;
    }
}
