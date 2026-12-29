using Avalonia.Controls;
using FlyerFlipper.UI.Chrome;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        NativeWindowFrame.HideBehindContent(this);
    }

    public MainWindow(MainWindowViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }
}
