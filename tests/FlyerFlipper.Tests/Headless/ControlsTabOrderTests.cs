using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Headless;

public class ControlsTabOrderTests
{
    /// <summary>The Presets button is above the steps, but less used: Tab goes through the steps and their settings first.</summary>
    [AvaloniaTheory]
    [InlineData(LayoutOrientation.Vertical)]
    [InlineData(LayoutOrientation.Horizontal)]
    public async Task Tab_GoesFromNamesToTheSteps_AndReachesPresetsLast(LayoutOrientation orientation)
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        await app.LoadFolderAsync(3);
        app.Layout.SetOrientation(orientation);
        app.PipelineList.SelectByName("Resize");
        Tick();
        window.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "NameWildcardInput").Focus();

        var stops = new List<Control>();
        do
        {
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            Tick();
            stops.Add((Control)window.FocusManager!.GetFocusedElement()!);
        }
        while (stops[^1] is not ThumbnailGridView && stops.Count < 40);

        var names = stops.Select(s => s.Name).ToList();
        Assert.IsType<ListBoxItem>(stops[0]);
        Assert.Contains("AddButton", names);
        Assert.Contains("ModeInput", names);
        Assert.Equal("PresetsMenuButton", names[^2]);

        window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Shift);
        Tick();
        Assert.Equal("PresetsMenuButton", ((Control)window.FocusManager!.GetFocusedElement()!).Name);
    }

    private static void Tick()
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }
}
