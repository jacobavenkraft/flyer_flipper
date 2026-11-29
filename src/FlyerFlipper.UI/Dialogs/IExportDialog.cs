using FlyerFlipper.UI.ViewModels;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.UI.Dialogs;

/// <summary>Shows the Export All dialog and completes when it closes.</summary>
/// <remarks>An interface so the File menu command can be tested without a window.</remarks>
public interface IExportDialog
{
    Task ShowAsync();
}

/// <summary>Shows an <see cref="ExportDialogWindow"/> modally over the main window, centred on it.</summary>
public sealed class WindowExportDialog : IExportDialog
{
    private readonly Func<ExportViewModel> _createViewModel;

    public WindowExportDialog(Func<ExportViewModel> createViewModel) => _createViewModel = createViewModel;

    public async Task ShowAsync()
    {
        if (StorageLocations.TopWindow() is not { } owner)
        {
            return;
        }

        var dialog = new ExportDialogWindow(_createViewModel());
        DialogPositioner.CenterOn(dialog, owner);
        await dialog.ShowDialog(owner);
    }
}
