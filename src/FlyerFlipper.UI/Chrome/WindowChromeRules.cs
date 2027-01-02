using Avalonia.Controls;

namespace FlyerFlipper.UI.Chrome;

/// <summary>
/// Decisions behind the app-drawn window chrome (decision 20), kept free of any control so they can be tested.
/// </summary>
public static class WindowChromeRules
{
    /// <summary>Whether the window is maximized or full-screen, so that its maximize button restores it down instead.</summary>
    public static bool IsEnlarged(WindowState current) => current is WindowState.Maximized or WindowState.FullScreen;

    /// <summary>
    /// The state the maximize/restore button — or a double-click on the title bar — should move the window to.
    /// </summary>
    /// <remarks>
    /// Full-screen counts as "already enlarged", so it restores down rather than staying put. Minimized restores
    /// to maximized, matching what the OS title bar does when a minimized window is re-activated and toggled.
    /// </remarks>
    public static WindowState ToggleMaximized(WindowState current)
        => IsEnlarged(current)
            ? WindowState.Normal
            : WindowState.Maximized;

    /// <summary>
    /// Whether the app should draw resize grips. A maximized or full-screen window is sized by the OS, and grips
    /// along its edges would let the user resize it without first restoring it down.
    /// </summary>
    public static bool ShowsResizeGrips(WindowState current, bool canResize)
        => canResize && !IsEnlarged(current);

    /// <summary>
    /// Whether dragging the title bar should start an OS move. Where the OS restores a maximized window as it is
    /// dragged (<paramref name="osRestoresMaximized"/>), pulling it loose is left to the OS.
    /// </summary>
    public static bool CanDrag(WindowState current, bool osRestoresMaximized)
        => current is WindowState.Normal || (current is WindowState.Maximized && osRestoresMaximized);
}
