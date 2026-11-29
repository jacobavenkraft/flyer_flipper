using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.Tests.TestSupport;

/// <summary>Records that the Export dialog was asked for, without showing a window.</summary>
internal sealed class StubExportDialog : IExportDialog
{
    public int Calls { get; private set; }

    public Task ShowAsync()
    {
        Calls++;
        return Task.CompletedTask;
    }
}
