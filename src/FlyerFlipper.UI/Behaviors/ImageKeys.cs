using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>
/// Attached properties for moving through the images with the keyboard (decision 34). Each goes on a view and handles only
/// keys pressed while the focus is in that view, so no other control's keys are ever taken.
/// </summary>
public static class ImageKeys
{
    /// <summary>The thumbnail grid's keys: the arrows, Page Up/Down, Home and End move the selection, and Enter opens it.</summary>
    public static readonly AttachedProperty<ThumbnailGridViewModel?> GridProperty =
        AvaloniaProperty.RegisterAttached<Control, ThumbnailGridViewModel?>("Grid", typeof(ImageKeys));

    /// <summary>Single view's keys: Left and Right go to the previous and next image, and Escape back to the grid.</summary>
    public static readonly AttachedProperty<SingleImageViewModel?> SingleImageProperty =
        AvaloniaProperty.RegisterAttached<Control, SingleImageViewModel?>("SingleImage", typeof(ImageKeys));

    static ImageKeys()
    {
        GridProperty.Changed.AddClassHandler<Control, ThumbnailGridViewModel?>(
            (control, e) => Attach(control, OnGridKeyDown, e.NewValue.GetValueOrDefault() is not null));
        SingleImageProperty.Changed.AddClassHandler<Control, SingleImageViewModel?>(
            (control, e) => Attach(control, OnSingleImageKeyDown, e.NewValue.GetValueOrDefault() is not null));
    }

    public static ThumbnailGridViewModel? GetGrid(Control control) => control.GetValue(GridProperty);

    public static void SetGrid(Control control, ThumbnailGridViewModel? value) => control.SetValue(GridProperty, value);

    public static SingleImageViewModel? GetSingleImage(Control control) => control.GetValue(SingleImageProperty);

    public static void SetSingleImage(Control control, SingleImageViewModel? value) => control.SetValue(SingleImageProperty, value);

    private static void Attach(Control control, EventHandler<KeyEventArgs> handler, bool on)
    {
        control.RemoveHandler(InputElement.KeyDownEvent, handler);
        if (on)
        {
            control.AddHandler(InputElement.KeyDownEvent, handler);
        }
    }

    private static void OnGridKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || sender is not Control control || GetGrid(control) is not { } grid)
        {
            return;
        }

        GridMove? move = e.Key switch
        {
            Key.Left => GridMove.Left,
            Key.Right => GridMove.Right,
            Key.Up => GridMove.Up,
            Key.Down => GridMove.Down,
            Key.PageUp => GridMove.PageBack,
            Key.PageDown => GridMove.PageForward,
            Key.Home => GridMove.First,
            Key.End => GridMove.Last,
            _ => null,
        };

        if (move is { } m)
        {
            e.Handled = grid.MoveSelection(m);
        }
        else if (e.Key == Key.Enter)
        {
            e.Handled = grid.OpenSelected();
        }
    }

    private static void OnSingleImageKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || sender is not Control control || GetSingleImage(control) is not { } image)
        {
            return;
        }

        IRelayCommand? command = e.Key switch
        {
            Key.Left => image.PreviousCommand,
            Key.Right => image.NextCommand,
            Key.Escape => image.BackToGridCommand,
            _ => null,
        };

        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
            e.Handled = true;
        }
    }
}
