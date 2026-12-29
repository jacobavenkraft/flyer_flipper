using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for moving through the images with the keyboard, wherever in the window the focus is.</summary>
public static class ImageKeys
{
    /// <summary>
    /// Turns the image keys on for a window: Left, Right and Escape in single view, and the arrows, Page Up/Down, Home, End
    /// and Enter in the grid. Bound to the window's own DataContext, <c>{Binding}</c>.
    /// </summary>
    /// <remarks>
    /// Handled on the tunnel pass so focused controls (buttons, scroll viewers) can't swallow the keys first, except
    /// those that use the keys themselves. Window KeyBindings can't do this: they fire even while a TextBox has focus.
    /// </remarks>
    public static readonly AttachedProperty<MainWindowViewModel?> ViewModelProperty =
        AvaloniaProperty.RegisterAttached<Window, MainWindowViewModel?>("ViewModel", typeof(ImageKeys));

    static ImageKeys() => ViewModelProperty.Changed.AddClassHandler<Window, MainWindowViewModel?>(OnViewModelChanged);

    public static MainWindowViewModel? GetViewModel(Window window) => window.GetValue(ViewModelProperty);

    public static void SetViewModel(Window window, MainWindowViewModel? value) => window.SetValue(ViewModelProperty, value);

    private static void OnViewModelChanged(Window window, AvaloniaPropertyChangedEventArgs<MainWindowViewModel?> e)
    {
        window.RemoveHandler(InputElement.KeyDownEvent, OnPreviewKeyDown);

        if (e.NewValue.GetValueOrDefault() is not null)
        {
            window.AddHandler(InputElement.KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
        }
    }

    private static void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || sender is not Window window || GetViewModel(window) is not { } viewModel)
        {
            return;
        }

        if (viewModel.IsGridMode)
        {
            HandleGridKey(viewModel.ThumbnailGrid, e);
        }
        else
        {
            HandleSingleViewKey(viewModel.SingleImage, e);
        }
    }

    /// <summary>Text input keeps its caret keys, but not Escape. An open drop-down list keeps Escape, which closes it.</summary>
    private static void HandleSingleViewKey(SingleImageViewModel image, KeyEventArgs e)
    {
        IRelayCommand? command = e.Key switch
        {
            Key.Left when !IsTextInput(e.Source) => image.PreviousCommand,
            Key.Right when !IsTextInput(e.Source) => image.NextCommand,
            Key.Escape when !IsInOpenDropDown(e.Source) => image.BackToGridCommand,
            _ => null,
        };

        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
            e.Handled = true;
        }
    }

    /// <summary>
    /// Grid navigation keys (decision 34): arrows, Page Up/Down, Home/End move the selection, Enter opens it. They
    /// work wherever focus is, except in a control that uses those keys itself — text boxes, the steps list,
    /// drop-downs, sliders, menus — and Enter is left to a focused button.
    /// </summary>
    private static void HandleGridKey(ThumbnailGridViewModel grid, KeyEventArgs e)
    {
        if (UsesNavigationKeys(e.Source))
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
        else if (e.Key == Key.Enter && !IsInside<Button>(e.Source))
        {
            e.Handled = grid.OpenSelected();
        }
    }

    private static bool UsesNavigationKeys(object? source)
        => IsTextInput(source) || IsInside<ListBox>(source) || IsInside<ComboBox>(source) || IsInside<Slider>(source)
            || IsInside<MenuItem>(source) || IsInside<Menu>(source) || DropDownKeys.FindPopup(source) is not null;

    private static bool IsInOpenDropDown(object? source)
        => Find<ComboBox>(source) is { IsDropDownOpen: true } || DropDownKeys.FindPopup(source) is { IsOpen: true };

    /// <summary>
    /// Looks up both trees: the visual one for the parts inside a control's template, the logical one for an open
    /// drop-down list, which is drawn in a popup outside its control.
    /// </summary>
    private static T? Find<T>(object? source)
        where T : Visual
        => source as T ?? (source as Visual)?.FindAncestorOfType<T>()
            ?? (source as ILogical)?.FindLogicalAncestorOfType<T>();

    private static bool IsInside<T>(object? source)
        where T : Visual
        => Find<T>(source) is not null;

    private static bool IsTextInput(object? source) => IsInside<TextBox>(source);
}
