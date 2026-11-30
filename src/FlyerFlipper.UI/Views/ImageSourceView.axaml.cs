using Avalonia.Controls;
using Avalonia.Interactivity;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Views;

public partial class ImageSourceView : UserControl
{
    public ImageSourceView()
    {
        InitializeComponent();

        // The Names box applies on Enter (a KeyBinding) or when it loses focus (decision 29d). Its text binds on
        // every keystroke, so a reload never happens mid-typing: only these two commit it.
        NameWildcardInput.LostFocus += OnNameWildcardLostFocus;
    }

    private void OnNameWildcardLostFocus(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ImageSourceViewModel viewModel)
        {
            viewModel.CommitOptionsCommand.Execute(null);
        }
    }
}
