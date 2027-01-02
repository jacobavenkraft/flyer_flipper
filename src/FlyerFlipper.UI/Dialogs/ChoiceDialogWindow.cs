using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using FlyerFlipper.UI.Behaviors;

namespace FlyerFlipper.UI.Dialogs;

/// <summary>
/// The window behind <see cref="WindowChoiceDialog"/>: a title, a message and a row of buttons. It draws
/// its own frame, like the main window (decision 20), so it looks the same on Windows and Linux.
/// </summary>
/// <remarks>Built in code: it has no view model, only the request and two theme-brush lookups.</remarks>
public sealed class ChoiceDialogWindow : Window
{
    public ChoiceDialogWindow(ChoiceRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        Request = request;

        Title = request.Title;
        SystemDecorations = SystemDecorations.None;
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        MinWidth = 320;
        MaxWidth = 520;

        var title = new TextBlock
        {
            Name = "ChoiceTitle",
            Text = request.Title,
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

        var message = new TextBlock
        {
            Name = "ChoiceMessage",
            Text = request.Message,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(16, 0, 16, 16),
        };

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8,
            Margin = new Thickness(16, 0, 16, 16),
        };

        for (var i = 0; i < request.Choices.Count; i++)
        {
            var index = i;
            var button = new Button
            {
                Name = $"Choice{i}",
                Content = request.Choices[i],
                MinWidth = 88,
                HorizontalContentAlignment = HorizontalAlignment.Center,
                IsDefault = i == 0,
                IsCancel = i == request.CancelIndex,
            };
            if (i == 0)
            {
                button.Classes.Add("accent");
                ViewFocus.SetWhen(button, true); // otherwise the keyboard can stay with the window behind
            }

            button.Click += (_, _) => Close(index);
            buttons.Children.Add(button);
        }

        var layout = new StackPanel { Children = { titleBar, message, buttons } };

        var frame = new Border { BorderThickness = new Thickness(1), Child = layout };

        // Theme brushes, looked up live so the dialog follows the app's light/dark variant.
        frame.Bind(Border.BackgroundProperty, frame.GetResourceObservable("SystemControlBackgroundChromeMediumLowBrush"));
        frame.Bind(Border.BorderBrushProperty, frame.GetResourceObservable("SystemControlForegroundBaseMediumLowBrush"));
        Content = frame;
    }

    public ChoiceRequest Request { get; }
}

/// <summary>Shows a <see cref="ChoiceDialogWindow"/> modally over the top window (the main window, or the Export dialog).</summary>
public sealed class WindowChoiceDialog : IChoiceDialog
{
    public async Task<int> ShowAsync(ChoiceRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (AppWindows.Topmost() is not { } owner)
        {
            // No window to be modal over: treat as declined rather than guess.
            return request.CancelIndex;
        }

        var dialog = new ChoiceDialogWindow(request);
        DialogPositioner.CenterOn(dialog, owner);
        var answer = await dialog.ShowDialog<int?>(owner);
        return answer ?? request.CancelIndex;
    }
}
