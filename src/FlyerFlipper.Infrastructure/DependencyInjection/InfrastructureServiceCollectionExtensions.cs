using FlyerFlipper.Core.Presets;
using FlyerFlipper.Core.Settings;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Infrastructure.Settings;
using FlyerFlipper.Infrastructure.Source;
using Microsoft.Extensions.DependencyInjection;

namespace FlyerFlipper.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    /// <param name="services">The service collection.</param>
    /// <param name="settingsFilePath">
    /// Settings file location; defaults to <see cref="JsonSettingsStore.DefaultFilePath"/>. Presets are kept in a
    /// <c>presets</c> folder beside it.
    /// </param>
    public static IServiceCollection AddFlyerFlipperInfrastructure(this IServiceCollection services, string? settingsFilePath = null)
    {
        var settingsPath = settingsFilePath ?? JsonSettingsStore.DefaultFilePath;
        services.AddSingleton<IImageSource, FileSystemImageSource>();
        services.AddSingleton<ISettingsStore>(new JsonSettingsStore(settingsPath));
        services.AddSingleton<IPresetStore>(new JsonPresetStore(JsonPresetStore.FolderBeside(settingsPath)));
        return services;
    }
}
