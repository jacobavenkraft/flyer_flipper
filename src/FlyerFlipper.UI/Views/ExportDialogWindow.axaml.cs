using Avalonia.Controls;
using Avalonia.Input;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Views;

/// <summary>The modal Export All dialog (decision 28g). All behaviour is in <see cref="ExportViewModel"/>.</summary>
public partial class ExportDialogWindow : Window
{
    private readonly ExportViewModel? _viewModel;

    /// <summary>For the XAML previewer only.</summary>
    public ExportDialogWindow()
    {
        InitializeComponent();
    }

    public ExportDialogWindow(ExportViewModel viewModel)
        : this()
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        viewModel.CloseRequested += OnCloseRequested;
        ExportTitle.PointerPressed += OnTitlePressed;
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // Alt+F4 or the OS closing the window while exporting: stop the export first; the summary follows.
        if (_viewModel?.RequestCancel() == true)
        {
            e.Cancel = true;
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.CloseRequested -= OnCloseRequested;
        }

        base.OnClosed(e);
    }

    private void OnCloseRequested(object? sender, EventArgs e) => Close();

    private void OnTitlePressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            BeginMoveDrag(e);
        }
    }
}
