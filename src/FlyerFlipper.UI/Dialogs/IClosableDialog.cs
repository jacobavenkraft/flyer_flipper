using FlyerFlipper.UI.Behaviors;

namespace FlyerFlipper.UI.Dialogs;

/// <summary>A dialog's view model that has a say in when its window closes, through <see cref="DialogClose"/>.</summary>
public interface IClosableDialog
{
    /// <summary>Raised when the window should close.</summary>
    event EventHandler? CloseRequested;

    /// <summary>
    /// Called whenever the window is about to close, whoever asked. False keeps it open, for work that has to stop first;
    /// the view model may start stopping it here.
    /// </summary>
    bool TryClose();
}
