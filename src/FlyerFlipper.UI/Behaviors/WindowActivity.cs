using Avalonia.Controls;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Helps behaviors that move the focus to leave other windows alone.</summary>
internal static class WindowActivity
{
    /// <summary>
    /// Runs the action now if the window is active with no dialog open, and otherwise when it is next activated without
    /// one. Focusing a control in a window behind a dialog would take the keyboard away from the dialog.
    /// </summary>
    public static void RunWhenActive(Window window, Action action)
    {
        if (window.IsActive && window.OwnedWindows.Count == 0)
        {
            action();
            return;
        }

        window.Activated += OnActivated;

        // IsActive is not set yet here. The dialog may have opened before this arrived: then wait for the next one.
        void OnActivated(object? sender, EventArgs e)
        {
            if (window.OwnedWindows.Count == 0)
            {
                window.Activated -= OnActivated;
                action();
            }
        }
    }
}
