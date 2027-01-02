using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.UI.Behaviors;

namespace FlyerFlipper.Tests.Behaviors;

public class FlyoutOpeningTests
{
    [AvaloniaFact]
    public void TheCommand_RunsBeforeEachOpening_WhileItCan_UntilItIsRemoved()
    {
        var (runs, allowed) = (0, true);
        var text = new TextBlock();
        var flyout = new Flyout { Content = text };
        var button = new Button { Flyout = flyout };
        var window = new Window { Content = button };
        window.Show();
        FlyoutOpening.SetCommand(flyout, new RelayCommand(
            () =>
            {
                Assert.False(text.IsEffectivelyVisible && flyout.IsOpen); // not shown yet
                runs++;
            },
            () => allowed));

        OpenAndClose();
        OpenAndClose();
        Assert.Equal(2, runs);

        allowed = false;
        OpenAndClose(); // still opens
        allowed = true;
        FlyoutOpening.SetCommand(flyout, null);
        OpenAndClose();
        Assert.Equal(2, runs);
        window.Close();

        void OpenAndClose()
        {
            flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            Assert.True(flyout.IsOpen);
            flyout.Hide();
            Dispatcher.UIThread.RunJobs();
        }
    }
}
