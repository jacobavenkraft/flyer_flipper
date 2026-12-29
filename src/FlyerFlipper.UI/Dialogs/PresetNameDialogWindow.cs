using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using FlyerFlipper.Core.Presets;
using FlyerFlipper.UI.Behaviors;

namespace FlyerFlipper.UI.Dialogs;

/// <summary>Asks for a preset's name (decision 32i): Presets → Save as….</summary>
/// <remarks>An interface so view models can be tested without a window.</remarks>
public interface IPresetNameDialog
{
    /// <summary>Returns the name typed (trimmed, allowed by <see cref="PresetNames"/>), or null if the user cancelled.</summary>
    Task<string?> AskAsync(string initialName);
}

/// <summary>
/// The window behind <see cref="WindowPresetNameDialog"/>: a name box with Save and Cancel. Save stays off, with
/// the reason shown, while the name can't be used. Draws its own frame, like the other dialogs (decision 20).
/// </summary>
public sealed class PresetNameDialogWindow : Window
{
    private readonly TextBox _name;
    private readonly TextBlock _problem;
    private readonly Button _save;

    public PresetNameDialogWindow(string initialName)
    {
        Title = "Save preset";
        SystemDecorations = SystemDecorations.None;
        Width = 380;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var title = new TextBlock
        {
            Name = "PresetDialogTitle",
            Text = Title,
            FontWeight = FontWeight.SemiBold,
        };

        // No OS title bar: this strip, edge to edge, moves the window. Transparent so that it takes clicks everywhere.
        var titleBar = new Border
        {
            Name = "TitleBar",
            Background = Brushes.Transparent,
            Padding = new Thickness(16, 12),
            Child = title,
        };
        WindowDrag.SetIsDragArea(titleBar, true);

        var label = new TextBlock { Text = "Preset name", Margin = new Thickness(16, 0, 16, 4) };

        _name = new TextBox
        {
            Name = "PresetNameInput",
            Text = initialName,
            MaxLength = PresetNames.MaxLength + 20, // room for spaces that are trimmed off
            Margin = new Thickness(16, 0, 16, 0),
        };

        _problem = new TextBlock
        {
            Name = "PresetNameProblem",
            TextWrapping = TextWrapping.Wrap,
            FontSize = 12,
            Margin = new Thickness(16, 4, 16, 0),
            MinHeight = 16,
        };

        _save = new Button
        {
            Name = "PresetSave",
            Content = "Save",
            MinWidth = 88,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            IsDefault = true,
        };
        _save.Classes.Add("accent");
        _save.Click += (_, _) => Close(PresetNames.Clean(_name.Text));

        var cancel = new Button
        {
            Name = "PresetCancel",
            Content = "Cancel",
            MinWidth = 88,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            IsCancel = true,
        };
        cancel.Click += (_, _) => Close(null);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(16, 12, 16, 16),
            Children = { _save, cancel },
        };

        var frame = new Border
        {
            BorderThickness = new Thickness(1),
            Child = new StackPanel { Children = { titleBar, label, _name, _problem, buttons } },
        };

        // Theme brushes, looked up live so the dialog follows the app's light/dark variant.
        frame.Bind(Border.BackgroundProperty, frame.GetResourceObservable("SystemControlBackgroundChromeMediumLowBrush"));
        frame.Bind(Border.BorderBrushProperty, frame.GetResourceObservable("SystemControlForegroundBaseMediumLowBrush"));
        _problem.Bind(TextBlock.ForegroundProperty, _problem.GetResourceObservable("SystemControlErrorTextForegroundBrush"));
        Content = frame;

        _name.PropertyChanged += (_, e) =>
        {
            if (e.Property == TextBox.TextProperty)
            {
                Validate(showEmpty: true);
            }
        };
        Validate(showEmpty: false);

        Opened += (_, _) => Dispatcher.UIThread.Post(
            () =>
            {
                _name.Focus();
                _name.SelectAll();
            },
            DispatcherPriority.Loaded);
    }

    /// <summary>Turns Save off while the name can't be used, saying why (but not nagging about an empty box at first).</summary>
    private void Validate(bool showEmpty)
    {
        var problem = PresetNames.Problem(_name.Text);
        _save.IsEnabled = problem is null;
        _problem.Text = problem is not null && (showEmpty || PresetNames.Clean(_name.Text).Length > 0) ? problem : string.Empty;
    }
}

/// <summary>Shows a <see cref="PresetNameDialogWindow"/> modally over the top window.</summary>
public sealed class WindowPresetNameDialog : IPresetNameDialog
{
    public async Task<string?> AskAsync(string initialName)
    {
        if (AppWindows.Topmost() is not { } owner)
        {
            return null;
        }

        var dialog = new PresetNameDialogWindow(initialName);
        DialogPositioner.CenterOn(dialog, owner);
        return await dialog.ShowDialog<string?>(owner);
    }
}
