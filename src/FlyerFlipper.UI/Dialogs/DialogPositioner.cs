using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using FlyerFlipper.Core.Settings;

namespace FlyerFlipper.UI.Dialogs;

/// <summary>
/// Centres a dialog on its owner, or on the owner's screen, on every platform.
/// </summary>
/// <remarks>
/// <see cref="WindowStartupLocation.CenterOwner"/> is enough on Windows. Under WSLg it is not: X11 there
/// discards a position set before the window is mapped, so the dialog appears in the top-left corner of the
/// monitor. That is the same behaviour the main window's placement restore works around (decision 19), and
/// the fix is the same: keep the dialog invisible, apply the position once it is on screen, re-ask until the
/// window reports it back (allowing for WSLg's read-back origin offset), then reveal it.
/// <para>
/// The target is computed from the owner's <em>reported</em> position and compared with the dialog's
/// reported position, so whatever origin the platform reports in, the two agree with each other.
/// </para>
/// </remarks>
internal static class DialogPositioner
{
    private static readonly TimeSpan SettleDelay = TimeSpan.FromMilliseconds(150);
    private const int MaxAttempts = 5;

    /// <summary>Call before showing <paramref name="dialog"/>. Does nothing if it cannot work out a target.</summary>
    public static void CenterOn(Window dialog, Window owner)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(owner);

        // The right first guess on Windows, where the pre-show position is honoured.
        dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var opacity = dialog.Opacity;
        dialog.Opacity = 0;

        void Reveal() => dialog.Opacity = opacity;

        dialog.Opened += OnOpened;

        void OnOpened(object? sender, EventArgs e)
        {
            dialog.Opened -= OnOpened;
            if (Target(dialog, owner) is not { } target)
            {
                Reveal();
                return;
            }

            // Windows: CenterOwner already put it there, so nothing moves and nothing is hidden for long.
            if (dialog.Position == target)
            {
                Reveal();
                return;
            }

            var attempts = 0;
            PixelPoint? assigned = null;

            void Step()
            {
                if (!dialog.IsVisible)
                {
                    return; // answered or closed while we waited
                }

                var reported = dialog.Position;
                if ((assigned is not null && reported == target) || attempts++ >= MaxAttempts)
                {
                    Reveal();
                    return;
                }

                var next = target;
                if (assigned is { } last
                    && WindowPlacementRules.OriginCorrection(target.X, target.Y, last.X, last.Y, reported.X, reported.Y)
                        is { } corrected)
                {
                    next = new PixelPoint(corrected.X, corrected.Y);
                }

                assigned = next;
                dialog.Position = next;
                DispatcherTimer.RunOnce(Step, SettleDelay);
            }

            Step();
        }
    }

    /// <summary>The centred position, or null when the screens cannot be read.</summary>
    internal static PixelPoint? Target(Window dialog, Window owner)
    {
        var screen = owner.Screens.ScreenFromWindow(owner) ?? owner.Screens.Primary;
        if (screen is null)
        {
            return null;
        }

        var area = screen.WorkingArea;
        var (width, height) = PixelSize(dialog);

        // A minimized owner has no useful bounds; the screen centre is the fallback the user asked for.
        WindowArea? ownerArea = null;
        if (owner.WindowState != WindowState.Minimized)
        {
            var (ownerWidth, ownerHeight) = PixelSize(owner);
            ownerArea = new WindowArea(owner.Position.X, owner.Position.Y, ownerWidth, ownerHeight);
        }

        var (x, y) = WindowPlacementRules.CenterDialog(
            ownerArea, width, height, new ScreenArea(area.X, area.Y, area.Width, area.Height, screen.Scaling));
        return new PixelPoint(x, y);
    }

    /// <summary>The window's outer size in screen pixels.</summary>
    private static (int Width, int Height) PixelSize(Window window)
    {
        var size = window.FrameSize ?? window.ClientSize;
        var scaling = window.DesktopScaling;
        return ((int)Math.Round(size.Width * scaling), (int)Math.Round(size.Height * scaling));
    }
}
