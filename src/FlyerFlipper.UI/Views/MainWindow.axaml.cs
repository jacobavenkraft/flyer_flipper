using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.UI.Chrome;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        NativeWindowFrame.HideBehindContent(this);
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);

        // The window draws its own chrome (decision 20), so it also owns the resize border.
        PropertyChanged += (_, e) =>
        {
            if (e.Property == WindowStateProperty || e.Property == CanResizeProperty)
            {
                SyncResizeGrips();
            }
        };

        SyncResizeGrips();
    }

    private void SyncResizeGrips()
        => ResizeGrips.IsVisible = WindowChromeRules.ShowsResizeGrips(WindowState, CanResize);

    private void OnResizeGripPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Control { Tag: WindowEdge edge } && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            BeginResizeDrag(edge, e);
        }
    }

    public MainWindow(MainWindowViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }

    /// <summary>
    /// Single-image navigation keys. Handled on the tunnel pass so focused controls (buttons,
    /// scroll viewers) can't swallow the arrows first — except text input, which keeps its caret keys.
    /// Window KeyBindings aren't used here because they fire even while a TextBox has focus.
    /// </summary>
    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None || DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        if (viewModel.IsGridMode)
        {
            HandleGridKey(viewModel.ThumbnailGrid, e);
            return;
        }

        IRelayCommand? command = e.Key switch
        {
            Key.Left when !IsTextInput(e.Source) => viewModel.SingleImage.PreviousCommand,
            Key.Right when !IsTextInput(e.Source) => viewModel.SingleImage.NextCommand,
            Key.Escape => viewModel.SingleImage.BackToGridCommand,
            _ => null,
        };

        // Commands are disabled outside single-image mode, so keys pass through untouched there.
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
            || IsInside<MenuItem>(source) || IsInside<Menu>(source);

    private static bool IsInside<T>(object? source)
        where T : Visual
        => source is T || (source as Visual)?.FindAncestorOfType<T>() is not null;

    private static bool IsTextInput(object? source) => IsInside<TextBox>(source);
}
