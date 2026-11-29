using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace FlyerFlipper.UI.Dialogs;

/// <summary>Finds the app's windows at call time.</summary>
/// <remarks>
/// Looked up rather than injected, because the dialogs are registered before any window exists. Same
/// approach as <c>AvaloniaApplicationShutdown</c>.
/// </remarks>
internal static class AppWindows
{
    /// <summary>
    /// The most recently opened window that is still showing: the window a new dialog or picker belongs to.
    /// That is the Export dialog while it is open, else the main window. A dialog owned by a window that is
    /// hidden behind a modal one would open underneath it.
    /// </summary>
    /// <remarks>A <see cref="Window"/> is a <see cref="TopLevel"/>, so pickers use its storage provider directly.</remarks>
    public static Window? Topmost()
    {
        var desktop = Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        return desktop?.Windows.LastOrDefault(w => w.IsVisible) ?? desktop?.MainWindow;
    }
}
