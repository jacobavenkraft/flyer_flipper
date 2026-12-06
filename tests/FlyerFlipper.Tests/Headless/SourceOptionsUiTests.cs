using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Source;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Headless;

/// <summary>The source-options row under the folder box (decision 29), in a real window.</summary>
public class SourceOptionsUiTests
{
    private static T Named<T>(Visual root, string name) where T : Control
        => root.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    private static void Click(Window window, Control control)
    {
        var centre = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static async Task LoadedAsync(AppHarness app, int images = 3)
    {
        await app.LoadFolderAsync(images);
        await AppHarness.WaitUntilAsync(() => app.Catalog.Query is not null);
    }

    [AvaloniaFact]
    public void TheOptionsRow_SitsUnderTheFolderBox_WithItsThreeControls()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();

        var folderBox = Named<TextBox>(window, "FolderPathInput");
        var subfolders = Named<CheckBox>(window, "IncludeSubfoldersInput");
        var formats = Named<FormatsDropDown>(window, "FormatsInput");
        var names = Named<TextBox>(window, "NameWildcardInput");

        var boxBottom = folderBox.TranslatePoint(new Point(0, folderBox.Bounds.Height), window)!.Value.Y;
        Assert.All(new Control[] { subfolders, formats, names }, c => Assert.True(c.TranslatePoint(default, window)!.Value.Y >= boxBottom));
        Assert.Equal("JPG, PNG, BMP, WebP", Named<TextBlock>(formats, "FormatsText").Text);
        Assert.Equal("*", names.Text);
    }

    [AvaloniaFact]
    public async Task TickingIncludeSubfolders_ReloadsTheFolder()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        await LoadedAsync(app);

        Click(window, Named<CheckBox>(window, "IncludeSubfoldersInput"));
        await AppHarness.WaitUntilAsync(() => app.Catalog.Query!.Recursive);

        Assert.True(app.ImageSource.IncludeSubfolders);
    }

    [AvaloniaFact]
    public async Task TheFormatsDropDown_OpensACheckedList_AndApplyingHappensOnClose()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        await LoadedAsync(app);
        var dropDown = Named<FormatsDropDown>(window, "FormatsInput");

        Click(window, Named<ToggleButton>(dropDown, "FormatsButton"));

        var popup = Named<Popup>(dropDown, "FormatsPopup");
        Assert.True(popup.IsOpen);
        Assert.True(app.ImageSource.IsFormatsDropDownOpen);
        var checks = popup.Child!.GetVisualDescendants().OfType<CheckBox>().ToArray();
        Assert.Equal(["JPG", "PNG", "BMP", "WebP"], checks.Select(c => c.Content));

        checks[0].IsChecked = false; // JPG
        checks[2].IsChecked = false; // BMP
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("PNG, WebP", Named<TextBlock>(dropDown, "FormatsText").Text);
        Assert.Equal(ImageSourceQuery.DefaultFormatWildcard, app.Catalog.Query!.FormatWildcard); // still open

        popup.IsOpen = false; // as a light dismiss does
        Dispatcher.UIThread.RunJobs();
        await AppHarness.WaitUntilAsync(() => app.Catalog.Query!.FormatWildcard == "*.png;*.webp");

        Assert.False(app.ImageSource.IsFormatsDropDownOpen);
        Assert.Equal([ImageFileFormat.Png, ImageFileFormat.Webp], app.ImageSource.Settings.SelectedFormats);
    }

    [AvaloniaFact]
    public async Task UncheckingEveryFormat_ReadsNone_AndEmptiesTheGrid()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        await LoadedAsync(app);
        var dropDown = Named<FormatsDropDown>(window, "FormatsInput");

        app.ImageSource.IsFormatsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        foreach (var check in Named<Popup>(dropDown, "FormatsPopup").Child!.GetVisualDescendants().OfType<CheckBox>())
        {
            check.IsChecked = false;
        }

        app.ImageSource.IsFormatsDropDownOpen = false;
        Dispatcher.UIThread.RunJobs();
        await AppHarness.WaitUntilAsync(() => app.Catalog.Query!.FormatWildcard.Length == 0 && app.ImageSource.StatusMessage != "Loading…");
        Assert.True(app.Grid.IsEmpty);

        Assert.Equal("None", Named<TextBlock>(dropDown, "FormatsText").Text);
        Assert.Equal("No images: no formats are selected.", app.ImageSource.StatusMessage);
    }

    [AvaloniaFact]
    public async Task TheNamesBox_AppliesOnEnter()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        await LoadedAsync(app);
        var names = Named<TextBox>(window, "NameWildcardInput");

        names.Focus();
        names.Text = "IMG_*";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("*", app.Catalog.Query!.NameWildcard); // typing alone does not reload

        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        await AppHarness.WaitUntilAsync(() => app.Catalog.Query!.NameWildcard == "IMG_*");
    }

    [AvaloniaFact]
    public async Task TheNamesBox_AppliesWhenItLosesFocus()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        await LoadedAsync(app);
        var names = Named<TextBox>(window, "NameWildcardInput");

        names.Focus();
        names.Text = "PIC_*";
        Named<TextBox>(window, "FolderPathInput").Focus();
        Dispatcher.UIThread.RunJobs();

        await AppHarness.WaitUntilAsync(() => app.Catalog.Query!.NameWildcard == "PIC_*");
    }

    /// <summary>
    /// The drop-down borrows the Fluent ComboBox's resources so it looks like one; a misspelt key would
    /// silently leave it unstyled, so check every key it names exists in both themes.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void TheFormatsDropDown_UsesComboBoxResourcesThatExist(string variant)
    {
        var theme = variant == "Dark" ? Avalonia.Styling.ThemeVariant.Dark : Avalonia.Styling.ThemeVariant.Light;
        string[] keys =
        [
            "ComboBoxBackground", "ComboBoxBorderBrush", "ComboBoxBorderThemeThickness", "ControlCornerRadius",
            "ComboBoxBackgroundPointerOver", "ComboBoxBorderBrushPointerOver", "ComboBoxBackgroundPressed",
            "ComboBoxBorderBrushPressed", "ComboBoxForeground", "ComboBoxDropDownGlyphForeground",
            "ComboBoxDropDownBackground", "ComboBoxDropDownBorderBrush", "OverlayCornerRadius",
        ];

        var missing = keys.Where(k => !Application.Current!.TryFindResource(k, theme, out _)).ToArray();

        Assert.Empty(missing);
    }

    [AvaloniaFact]
    public void InTheHorizontalLayout_TheRowWrapsInsideThePanel()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.Layout.SetOrientation(LayoutOrientation.Horizontal);
        Dispatcher.UIThread.RunJobs();

        // Measure against the panel's content edge (where the Load button ends), not the row itself:
        // an over-wide child makes the row over-wide too, and the side panel then clips both.
        var load = Named<Button>(window, "LoadButton");
        var panelRight = load.TranslatePoint(new Point(load.Bounds.Width, 0), window)!.Value.X;
        var row = Named<WrapPanel>(window, "SourceOptions");
        Control[] controls = [.. row.Children, Named<FormatsDropDown>(window, "FormatsInput"), Named<TextBox>(window, "NameWildcardInput")];
        foreach (var control in controls)
        {
            var right = control.TranslatePoint(new Point(control.Bounds.Width, 0), window)!.Value.X;
            Assert.True(right <= panelRight + 0.5, $"{control.GetType().Name} {control.Name} ends at {right}, past the panel edge at {panelRight}");
        }
    }

    [AvaloniaFact]
    public void TheFormatsBox_TakesItsPreferredWidth_WhenThereIsRoom_AndGivesWayInTheNarrowPanel()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var formats = Named<FormatsDropDown>(window, "FormatsInput");
        var names = Named<TextBox>(window, "NameWildcardInput");
        Assert.True(formats.PreferredWidth > 0);
        formats.PreferredWidth = 320; // clearly wider than the text needs in any font (the headless one is wider)
        Dispatcher.UIThread.RunJobs();

        // Vertical layout: the full window width, so one row at the preferred width.
        Assert.Equal(formats.PreferredWidth, formats.Bounds.Width, 0.5);
        Assert.Equal(formats.TranslatePoint(default, window)!.Value.Y, names.TranslatePoint(default, window)!.Value.Y, 0.5);

        app.Layout.SetOrientation(LayoutOrientation.Horizontal);
        Dispatcher.UIThread.RunJobs();
        var load = Named<Button>(window, "LoadButton");
        var panelRight = load.TranslatePoint(new Point(load.Bounds.Width, 0), window)!.Value.X;
        var formatsRight = formats.TranslatePoint(new Point(formats.Bounds.Width, 0), window)!.Value.X;

        Assert.Equal(panelRight, formatsRight, 0.5); // fills the line, no further
        Assert.True(formats.Bounds.Width < formats.PreferredWidth);
    }

    [AvaloniaFact]
    public void InTheHorizontalLayout_TheFormatsAndNamesBoxes_LineUpOnTheirLeftEdges()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.Layout.SetOrientation(LayoutOrientation.Horizontal);
        Dispatcher.UIThread.RunJobs();

        var formats = Named<FormatsDropDown>(window, "FormatsInput").TranslatePoint(default, window)!.Value;
        var names = Named<TextBox>(window, "NameWildcardInput").TranslatePoint(default, window)!.Value;

        Assert.True(names.Y > formats.Y, "expected Names to wrap below Formats in the narrow panel");
        Assert.Equal(formats.X, names.X, 0.5);
    }

    /// <summary>
    /// The Fluent toggle shrinks to scale(0.98) while pressed; the Popup places itself from that rendered
    /// transform when a click opens it, so the list landed a pixel or two high, over the button's border.
    /// </summary>
    [AvaloniaFact]
    public void TheFormatsButton_DoesNotShrinkWhilePressed()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var button = Named<ToggleButton>(Named<FormatsDropDown>(window, "FormatsInput"), "FormatsButton");
        var centre = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;

        window.MouseDown(centre, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.True(button.IsPressed);

        Assert.True(button.RenderTransform is null || button.RenderTransform.Value.IsIdentity, $"pressed transform: {button.RenderTransform?.Value}");
        window.MouseUp(centre, MouseButton.Left);
    }

    /// <summary>
    /// Open, a ComboBox shows its normal colours (the pointer no longer counts as over it once the list is up).
    /// Painting the open state in the pressed colours made the button flash pressed → hover → pressed on a click.
    /// </summary>
    [AvaloniaFact]
    public void WhileOpen_TheFormatsButton_LooksLikeAClosedComboBox()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        var button = Named<ToggleButton>(Named<FormatsDropDown>(window, "FormatsInput"), "FormatsButton");
        var presenter = button.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>()
            .First(p => p.Name == "PART_ContentPresenter");

        app.ImageSource.IsFormatsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();

        Assert.True(button.IsChecked);
        Assert.True(button.TryFindResource("ComboBoxBackground", button.ActualThemeVariant, out var background));
        Assert.True(button.TryFindResource("ComboBoxBorderBrush", button.ActualThemeVariant, out var border));
        Assert.Same(background, presenter.Background);
        Assert.Same(border, presenter.BorderBrush);
        app.ImageSource.IsFormatsDropDownOpen = false;
    }

    [AvaloniaFact]
    public async Task SubfolderImages_AreLabelledByTheirRelativePath()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.SetImages(
            new ImageReference(Path.Combine(AppHarness.Folder, "2024", "flyer.png"), Path.Combine("2024", "flyer.png")),
            new ImageReference(Path.Combine(AppHarness.Folder, "flyer.png"), "flyer.png"));
        app.ImageSource.FolderPath = AppHarness.Folder;
        await app.ImageSource.LoadFolderCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();

        var labels = window.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).ToArray();
        Assert.Contains(Path.Combine("2024", "flyer.png"), labels);

        app.Viewport.ShowSingle(0);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(Path.Combine("2024", "flyer.png"), app.Single.DisplayName);
    }
}
