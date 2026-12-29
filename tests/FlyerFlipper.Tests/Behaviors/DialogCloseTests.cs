using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using FlyerFlipper.UI.Behaviors;
using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.Tests.Behaviors;

public class DialogCloseTests
{
    [AvaloniaFact]
    public void TheWindow_ClosesWhenTheViewModelAsks_AndLetsGoOfIt()
    {
        var dialog = new FakeDialog();
        var window = Show(dialog);
        Assert.Equal(1, dialog.Listeners);

        dialog.RequestClose();
        Dispatcher.UIThread.RunJobs();

        Assert.False(window.IsVisible);
        Assert.Equal(0, dialog.Listeners);
    }

    [AvaloniaFact]
    public void TheWindow_StaysOpenWhileTheViewModelRefuses()
    {
        var dialog = new FakeDialog { MayClose = false };
        var window = Show(dialog);

        window.Close();
        dialog.RequestClose(); // its own request doesn't skip the question
        Dispatcher.UIThread.RunJobs();
        Assert.True(window.IsVisible);
        Assert.Equal(2, dialog.Asked);

        dialog.MayClose = true;
        window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public void AReplacedViewModel_NoLongerHasASay()
    {
        var old = new FakeDialog { MayClose = false };
        var window = Show(old);

        DialogClose.SetDialog(window, null);
        Assert.Equal(0, old.Listeners);
        old.RequestClose();
        Assert.True(window.IsVisible);

        window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.False(window.IsVisible);
        Assert.Equal(0, old.Asked);
    }

    private static Window Show(IClosableDialog dialog)
    {
        var window = new Window();
        DialogClose.SetDialog(window, dialog);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private sealed class FakeDialog : IClosableDialog
    {
        public event EventHandler? CloseRequested;

        public bool MayClose { get; set; } = true;

        public int Asked { get; private set; }

        public int Listeners => CloseRequested?.GetInvocationList().Length ?? 0;

        public void RequestClose() => CloseRequested?.Invoke(this, EventArgs.Empty);

        public bool TryClose()
        {
            Asked++;
            return MayClose;
        }
    }
}
