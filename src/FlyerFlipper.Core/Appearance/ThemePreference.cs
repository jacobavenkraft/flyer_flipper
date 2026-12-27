namespace FlyerFlipper.Core.Appearance;

/// <summary>
/// The theme the user chose (Slice 22). Shared by the menu (which shows and changes it), the theme applier
/// (which hands it to Avalonia) and the settings coordinator (which restores and saves it).
/// </summary>
public sealed class ThemePreference
{
    public AppTheme Theme { get; private set; } = AppTheme.System;

    /// <summary>Raised after <see cref="Theme"/> changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Sets the theme; a value that is not an <see cref="AppTheme"/> (a damaged file) means <see cref="AppTheme.System"/>.</summary>
    public void Set(AppTheme theme)
    {
        var clean = Enum.IsDefined(theme) ? theme : AppTheme.System;
        if (clean == Theme)
        {
            return;
        }

        Theme = clean;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
