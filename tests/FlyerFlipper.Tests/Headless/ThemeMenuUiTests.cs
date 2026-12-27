using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using FlyerFlipper.Core.Appearance;
using FlyerFlipper.UI.Theming;

namespace FlyerFlipper.Tests.Headless;

/// <summary>View ▸ Theme (Slice 22).</summary>
public class ThemeMenuUiTests
{
    [AvaloniaFact]
    public void TheThemeMenu_ChecksExactlyTheChosenTheme_AndChoosingOne_RestylesTheWindow()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        // The app applies to the Application; here to the window, so other tests' shared Application is untouched.
        using var applier = new ThemeApplier(app.Theme, v => window.RequestedThemeVariant = v, operatingSystemReportsPreference: true);
        var items = window.GetLogicalDescendantsOfName("ThemeMenu").Items.OfType<MenuItem>().ToList();

        Assert.Equal(["Follow _System", "_Light", "_Dark"], items.Select(i => i.Header as string));
        Assert.Equal([true, false, false], items.Select(i => i.IsChecked));

        items[2].Command!.Execute(items[2].CommandParameter);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(AppTheme.Dark, app.Theme.Theme);
        Assert.Equal([false, false, true], items.Select(i => i.IsChecked));
        Assert.Equal(ThemeVariant.Dark, window.ActualThemeVariant);

        items[1].Command!.Execute(items[1].CommandParameter);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal([false, true, false], items.Select(i => i.IsChecked));
        Assert.Equal(ThemeVariant.Light, window.ActualThemeVariant);
    }
}
