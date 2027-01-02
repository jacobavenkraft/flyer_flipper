using Avalonia.Controls;

namespace FlyerFlipper.UI.Views;

/// <summary>
/// The app-drawn title bar (decision 20): window title, app mark, and the minimize / maximize-restore / close
/// buttons. It works the window it is in, so it needs no wiring.
/// </summary>
/// <remarks>
/// Everything here replaces something the OS title bar used to provide, because the window sets
/// <see cref="Window.SystemDecorations"/> to <see cref="SystemDecorations.None"/> (on Windows, hides the native frame
/// behind its content: <see cref="Chrome.NativeWindowFrame"/>).
/// </remarks>
public partial class CaptionBar : UserControl
{
    public CaptionBar()
    {
        InitializeComponent();
    }
}
