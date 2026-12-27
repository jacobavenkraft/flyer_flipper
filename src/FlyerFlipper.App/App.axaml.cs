using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using FlyerFlipper.Core.Appearance;
using FlyerFlipper.UI.Settings;
using FlyerFlipper.UI.Theming;
using FlyerFlipper.UI.Views;
using Microsoft.Extensions.DependencyInjection;

namespace FlyerFlipper.App;

public partial class App : Avalonia.Application
{
    internal static IServiceProvider Services { get; set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Restore saved state (decision 16): layout, scaling, the pipeline, and the selected step before the window is shown;
            // window placement as it is created; the folder and viewed image once it is open.
            var settings = Services.GetRequiredService<SettingsCoordinator>();
            var saved = settings.LoadAndApplyStartupState();

            // The theme restored above (Slice 22), applied before the window exists, then on every change. System
            // follows the OS, or is dark where the OS has no answer (Linux without an XDG desktop portal, e.g. WSLg),
            // rather than Avalonia's light fallback (decision 18).
            var theme = new ThemeApplier(
                Services.GetRequiredService<ThemePreference>(),
                variant => RequestedThemeVariant = variant,
                StartupTheme.OperatingSystemReportsPreference());

            var window = Services.GetRequiredService<MainWindow>();
            Services.GetRequiredService<WindowPlacementTracker>().Attach(window, saved.Window);

            void OnOpened(object? sender, EventArgs e)
            {
                window.Opened -= OnOpened;
                _ = settings.RestoreImagesAsync();
            }

            window.Opened += OnOpened;
            desktop.Exit += (_, _) =>
            {
                settings.Flush();
                theme.Dispose();
            };
            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
