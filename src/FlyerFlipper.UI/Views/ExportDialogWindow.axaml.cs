using Avalonia.Controls;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Views;

/// <summary>The modal Export All dialog (decision 28g). All behaviour is in <see cref="ExportViewModel"/>.</summary>
public partial class ExportDialogWindow : Window
{
    /// <summary>For the XAML previewer only.</summary>
    public ExportDialogWindow()
    {
        InitializeComponent();
    }

    public ExportDialogWindow(ExportViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
    }
}
