using Avalonia.Controls;
using Avalonia.Platform;

namespace FlyerFlipper.UI.Chrome;

/// <summary>
/// Gives a window that draws its own chrome (decision 20) the native frame Windows expects, without showing it.
/// </summary>
/// <remarks>
/// <see cref="SystemDecorations.None"/> removes the caption and sizing-frame window styles, and Windows only offers
/// snapping (the layouts at the top of the screen, dragging to an edge, Win+arrow) to windows that have them; window
/// managers such as PowerToys FancyZones check them too. So on Windows the window keeps its full decorations and the
/// app's content is extended over them. Adding the styles back to an undecorated window would not do: Avalonia works
/// out the window's size from its styles, so it would open larger than asked for.
/// </remarks>
internal static class NativeWindowFrame
{
    private const uint WM_NCHITTEST = 0x0084;
    private const nint HTCLIENT = 1;

    /// <summary>Call before the window is shown. Does nothing on other platforms.</summary>
    public static void HideBehindContent(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        window.ExtendClientAreaToDecorationsHint = true;
        window.ExtendClientAreaChromeHints = ExtendClientAreaChromeHints.NoChrome;
        window.ExtendClientAreaTitleBarHeightHint = 0;
        window.SystemDecorations = SystemDecorations.Full;

        Win32Properties.AddWndProcHookCallback(window, OnWindowMessage);
    }

    /// <summary>
    /// Every point belongs to the app: its title bar and resize grips start the moves and resizes. Otherwise the
    /// invisible frame would take the mouse along the edges, over part of the scroll bars and the corner grips.
    /// </summary>
    private static IntPtr OnWindowMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != WM_NCHITTEST)
        {
            return IntPtr.Zero;
        }

        handled = true;
        return HTCLIENT;
    }
}
