using Avalonia.Styling;
using FlyerFlipper.Core.Appearance;

namespace FlyerFlipper.UI.Theming;

/// <summary>
/// Hands the chosen theme (Slice 22) to Avalonia: once when created, then on every change, so switching in the
/// View menu restyles the open window at once.
/// </summary>
public sealed class ThemeApplier : IDisposable
{
    private readonly ThemePreference _preference;
    private readonly Action<ThemeVariant> _apply;
    private readonly bool _operatingSystemReportsPreference;

    /// <param name="apply">Sets the variant, i.e. <c>Application.RequestedThemeVariant</c>.</param>
    /// <param name="operatingSystemReportsPreference">See <see cref="StartupTheme.OperatingSystemReportsPreference"/>.</param>
    public ThemeApplier(ThemePreference preference, Action<ThemeVariant> apply, bool operatingSystemReportsPreference)
    {
        _preference = preference;
        _apply = apply;
        _operatingSystemReportsPreference = operatingSystemReportsPreference;
        Apply();
        _preference.Changed += OnChanged;
    }

    /// <summary>
    /// Light and Dark are forced. System asks the OS (<see cref="ThemeVariant.Default"/>), except where the OS has
    /// no answer, where it is dark rather than Avalonia's light fallback (decision 18).
    /// </summary>
    public static ThemeVariant VariantFor(AppTheme theme, bool operatingSystemReportsPreference) => theme switch
    {
        AppTheme.Light => ThemeVariant.Light,
        AppTheme.Dark => ThemeVariant.Dark,
        _ => StartupTheme.Decide(operatingSystemReportsPreference) == StartupThemeDecision.ForceDark
            ? ThemeVariant.Dark
            : ThemeVariant.Default,
    };

    private void OnChanged(object? sender, EventArgs e) => Apply();

    private void Apply() => _apply(VariantFor(_preference.Theme, _operatingSystemReportsPreference));

    public void Dispose() => _preference.Changed -= OnChanged;
}
