using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.UI.Dialogs;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Headless;

public class PresetsUiTests
{
    private static Button PresetsButton(Window window)
        => window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PresetsMenuButton");

    private static TextBlock Named(Window window, string name)
        => window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == name);

    /// <summary>Opens the Presets menu and returns the texts it shows (separators as "-").</summary>
    private static (MenuFlyout Menu, string[] Items) OpenMenu(Window window)
    {
        var button = PresetsButton(window);
        var menu = Assert.IsType<MenuFlyout>(button.Flyout);
        menu.ShowAt(button);
        Dispatcher.UIThread.RunJobs();
        return (menu, Shown(menu));
    }

    /// <summary>The text a menu row shows; "-" for a separator.</summary>
    private static string Text(Control row)
        => row is Separator || row.Classes.Contains(":separator")
            ? "-"
            : row.GetVisualDescendants().OfType<TextBlock>().First(t => t.IsEffectivelyVisible).Text!;

    private static MenuItem Item(MenuFlyout menu, string text) => Rows(Presenter(menu)).OfType<MenuItem>().Single(i => Text(i) == text);

    private static Control[] Rows(ItemsControl menu) => [.. menu.GetRealizedContainers()];

    [AvaloniaFact]
    public void ThePresetsButton_SitsOnTheHeadingLine_AndAddsNoHeight()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var heading = Named(window, "PipelineHeading");
        var button = PresetsButton(window);
        var line = heading.GetVisualParent<Panel>()!;

        Assert.Equal("Presets", Named(window, "PresetsButtonText").Text);

        // From the divider to the list: 12 px, the heading, 6 px, as before the button (whatever the font).
        var divider = window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "SectionDivider");
        double Top(Visual v) => v.TranslatePoint(default, window)!.Value.Y;
        var dividerBottom = Top(divider) + divider.Bounds.Height;
        Assert.Equal(heading.Bounds.Height + 18, Top(line) + line.Bounds.Height + line.Margin.Bottom - dividerBottom, 1);
        Assert.Equal(12, Top(heading) - dividerBottom, 1);

        // The button fills the line, centred on the heading, to the right of it.
        Assert.Equal(line.Bounds.Height, button.Bounds.Height, 1);
        Assert.Equal(Top(heading) + (heading.Bounds.Height / 2), Top(button) + (button.Bounds.Height / 2), tolerance: 0.5); // 4 px above, 5 below
        Assert.True(button.TranslatePoint(default, window)!.Value.X > heading.TranslatePoint(new Point(heading.Bounds.Width, 0), window)!.Value.X);

        // Clickable all over: a real click near its top edge opens the menu.
        var nearTop = button.TranslatePoint(new Point(button.Bounds.Width / 2, 1), window)!.Value;
        window.MouseDown(nearTop, MouseButton.Left);
        window.MouseUp(nearTop, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.True(button.Flyout!.IsOpen);
        button.Flyout.Hide();
    }

    /// <summary>
    /// On a real window a menu flyout with no items does not open at all, so the button did nothing when the menu was
    /// only filled as it opened. The headless platform opens an empty menu anyway, so this checks the menu is
    /// filled before it is ever opened.
    /// </summary>
    [AvaloniaFact]
    public void TheMenu_HasItemsBeforeItIsEverOpened()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();

        var menu = Assert.IsType<MenuFlyout>(PresetsButton(window).Flyout);

        Assert.False(menu.IsOpen);
        Assert.NotEmpty(menu.Items);
    }

    /// <summary>What the open menu actually shows: the rows of its presenter, not the flyout's items.</summary>
    private static string[] Shown(MenuFlyout menu) => [.. Rows(Presenter(menu)).Select(Text)];

    private static ItemsControl Presenter(MenuFlyout menu)
    {
        var popup = (Avalonia.Controls.Primitives.Popup)typeof(Avalonia.Controls.Primitives.PopupFlyoutBase)
            .GetProperty("Popup", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)!
            .GetValue(menu)!;
        return Assert.IsAssignableFrom<ItemsControl>(popup.Child);
    }

    private static void Click(Control row)
    {
        var top = TopLevel.GetTopLevel(row)!;
        var at = row.TranslatePoint(new Point(row.Bounds.Width / 2, row.Bounds.Height / 2), top)!.Value;
        top.MouseMove(at);
        top.MouseDown(at, MouseButton.Left);
        top.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Press(Window window, params PhysicalKey[] keys)
    {
        foreach (var key in keys)
        {
            window.KeyPressQwerty(key, RawInputModifiers.None);
            window.KeyReleaseQwerty(key, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }
    }

    [AvaloniaFact]
    public void ClickingAPreset_LoadsIt_AndClosesTheMenu_EachTime()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.Presets.Save("-"); // not taken for a separator
        app.Presets.Save("a_b");

        foreach (var name in new[] { "-", "a_b", "-" })
        {
            var (menu, items) = OpenMenu(window);
            Assert.Equal(["Save _as…", "-", "-", "a_b", "-", "_Delete"], items);
            Click(Rows(Presenter(menu))[name == "-" ? 2 : 3]);
            Assert.Equal(name, app.Presets.CurrentName);
            Assert.False(menu.IsOpen);
        }
    }

    [AvaloniaFact]
    public void TheDeleteMenu_ListsThePresets_AndAsksBeforeDeletingTheOneClicked()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.Presets.Save("First");
        app.Presets.Save("a_b");
        var (menu, _) = OpenMenu(window);
        var delete = Item(menu, "_Delete");
        delete.Open();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(["a_b", "First"], Rows(delete).Select(Text));

        Click(Rows(delete)[0]);

        Assert.Contains("\"a_b\"", Assert.Single(app.Choices.Requests).Message);
        Assert.False(menu.IsOpen);
    }

    [AvaloniaFact]
    public void TheKeys_SkipTheLines_AndEnterLoadsThePreset()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.StepOf(ProcessorTypeIds.Invert).IsEnabled = true;
        app.Presets.Save("First");
        app.Presets.Save("Second");
        PresetsButton(window).Focus();

        Press(window, PhysicalKey.Space, PhysicalKey.ArrowDown, PhysicalKey.Enter); // opens on Save as…; then First

        Assert.Equal("First", app.Presets.CurrentName);
        Assert.False(PresetsButton(window).Flyout!.IsOpen);
    }

    [AvaloniaFact]
    public void ScreenReaders_GetTheNamesShown()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.Presets.Save("a_b");
        var (menu, _) = OpenMenu(window);

        Assert.Equal(
            ["Save as…", "a_b", "Delete"],
            Rows(Presenter(menu)).Where(r => Text(r) != "-").Select(r => Avalonia.Automation.Peers.ControlAutomationPeer.CreatePeerForElement(r).GetName()));
        menu.Hide();
    }

    [AvaloniaFact]
    public void APresetSavedWhileTheAppRuns_IsShownTheNextTimeTheMenuOpens()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var (menu, _) = OpenMenu(window);
        Assert.Contains("No saved presets", Shown(menu));
        menu.Hide();
        Dispatcher.UIThread.RunJobs();

        app.PresetNameDialog.Answers.Enqueue("First");
        app.PresetsViewModel.SaveAsCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        (menu, _) = OpenMenu(window);
        Assert.Equal(["Save _as…", "-", "First", "-", "_Delete"], Shown(menu));
        menu.Hide();
        Dispatcher.UIThread.RunJobs();

        app.PresetNameDialog.Answers.Enqueue("Second");
        app.PresetsViewModel.SaveAsCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        (menu, _) = OpenMenu(window);
        Assert.Equal(["Save _as…", "-", "First", "Second", "-", "_Delete"], Shown(menu));
        Assert.True(Item(menu, "_Delete").IsEnabled);
        menu.Hide();
    }

    [AvaloniaFact]
    public void APresetAddedOutsideTheApp_IsListedWhenTheMenuOpens()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.PresetStore.Save("From elsewhere", []);

        var (menu, items) = OpenMenu(window);

        Assert.Contains("From elsewhere", items);
        menu.Hide();
    }

    [AvaloniaFact]
    public void WithNoPresets_TheMenuOffersSaveAs_AndSaysThereAreNone()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();

        var (menu, items) = OpenMenu(window);

        Assert.Equal(["Save _as…", "-", "No saved presets", "-", "_Delete"], items);
        Assert.False(Item(menu, "No saved presets").IsEnabled);
        Assert.False(Item(menu, "_Delete").IsEnabled);
        menu.Hide();
    }

    [AvaloniaFact]
    public void TheMenu_ListsThePresets_LoadsOneWhenClicked_AndOffersToSaveTheCurrentOneOnceEdited()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.StepOf(ProcessorTypeIds.Invert).IsEnabled = true;
        app.Presets.Save("Negative");
        app.StepOf(ProcessorTypeIds.Invert).IsEnabled = false;
        app.Presets.Save("Plain_old"); // an underscore is shown as is, not taken for an access key
        app.StepOf(ProcessorTypeIds.Flip).IsEnabled = true;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Plain_old*", Named(window, "PresetsButtonText").Text);

        var (menu, items) = OpenMenu(window);
        Assert.Equal(["Save \"Plain_old\"", "Save _as…", "-", "Negative", "Plain_old", "-", "_Delete"], items);

        var negative = Item(menu, "Negative");
        negative.Command!.Execute(negative.CommandParameter);
        menu.Hide();
        Dispatcher.UIThread.RunJobs();

        Assert.True(app.StepOf(ProcessorTypeIds.Invert).IsEnabled);
        Assert.False(app.StepOf(ProcessorTypeIds.Flip).IsEnabled);
        Assert.Equal("Negative", Named(window, "PresetsButtonText").Text);
        Assert.Empty(app.Choices.Requests); // loading doesn't ask
    }

    [AvaloniaFact]
    public void LoadingADamagedPreset_ShowsTheErrorInTheStatusBubble()
    {
        var store = new FlyerFlipper.Tests.TestSupport.InMemoryPresetStore();
        store.Damaged.Add("Broken");
        using var app = new AppHarness(store);
        var window = app.ShowWindow();

        var (menu, _) = OpenMenu(window);
        var broken = Item(menu, "Broken");
        broken.Command!.Execute(broken.CommandParameter);
        menu.Hide();
        Dispatcher.UIThread.RunJobs();

        Assert.True(window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "SaveStatus").IsVisible);
        Assert.StartsWith("Could not load preset \"Broken\"", Named(window, "SaveStatusText").Text);
    }

    // ---- The name dialog -------------------------------------------------------------------------

    private static (PresetNameDialogWindow Dialog, Task<string?> Answer, Window Owner) ShowNameDialog(string initialName)
    {
        var owner = new Window();
        owner.Show();
        var dialog = new PresetNameDialogWindow(initialName);
        var answer = dialog.ShowDialog<string?>(owner);
        Dispatcher.UIThread.RunJobs();
        return (dialog, answer, owner);
    }

    private static T Child<T>(Window dialog, string name)
        where T : Control
        => dialog.GetLogicalDescendants().OfType<T>().Single(c => c.Name == name);

    [AvaloniaFact]
    public async Task TheNameDialog_StartsOnTheGivenName_AllSelected_AndEnterSavesItTrimmed()
    {
        var (dialog, answer, owner) = ShowNameDialog("Mono");
        var box = Child<TextBox>(dialog, "PresetNameInput");
        Assert.True(box.IsFocused);
        Assert.Equal((0, 4), (box.SelectionStart, box.SelectionEnd));

        dialog.KeyTextInput("  Poster  ");
        dialog.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal("Poster", await answer);
        owner.Close();
    }

    [AvaloniaFact]
    public void TheNameDialog_KeepsSaveOff_SayingWhy_WhileTheNameCantBeUsed()
    {
        var (dialog, _, owner) = ShowNameDialog(string.Empty);
        var box = Child<TextBox>(dialog, "PresetNameInput");
        var save = Child<Button>(dialog, "PresetSave");
        var problem = Child<TextBlock>(dialog, "PresetNameProblem");

        Assert.False(save.IsEnabled);
        Assert.Equal(string.Empty, problem.Text); // no nagging before anything is typed

        box.Text = "a/b";
        Assert.False(save.IsEnabled);
        Assert.Contains("can't contain", problem.Text);

        box.Text = "ab";
        Assert.True(save.IsEnabled);
        Assert.Equal(string.Empty, problem.Text);

        box.Text = " ";
        Assert.False(save.IsEnabled);
        Assert.Equal("Enter a name.", problem.Text);

        dialog.Close();
        owner.Close();
    }

    [AvaloniaFact]
    public async Task EscapeCancelsTheNameDialog()
    {
        var (dialog, answer, owner) = ShowNameDialog("Mono");

        dialog.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.Null(await answer);
        owner.Close();
    }
}
