using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Automation;
using Avalonia.Controls;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Views;

public partial class PresetsButton : UserControl
{
    /// <summary>
    /// The menu's one list of items, refilled in place. The open menu shows the list it was first given, so handing the
    /// flyout a new list each time left it showing the presets as they were at the first opening.
    /// </summary>
    private readonly ObservableCollection<Control> _items = [];
    private PresetsViewModel? _presets;

    public PresetsButton()
    {
        InitializeComponent();
        Menu.ItemsSource = _items;
        DataContextChanged += OnDataContextChanged;

        // Read the folder again on opening, so presets added or removed outside the app show up.
        Menu.Opening += (_, _) => _presets?.Refresh();
    }

    /// <summary>
    /// The menu is kept filled from the view model at all times, never left empty until it opens: a menu flyout with
    /// no items does not open at all (on a real window; the headless platform opens it regardless).
    /// </summary>
    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_presets is not null)
        {
            _presets.PropertyChanged -= OnPresetsPropertyChanged;
        }

        _presets = DataContext as PresetsViewModel;
        if (_presets is not null)
        {
            _presets.PropertyChanged += OnPresetsPropertyChanged;
            _presets.Refresh();
        }

        BuildMenu();
    }

    private void OnPresetsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(PresetsViewModel.Names) or nameof(PresetsViewModel.CanSaveCurrent) or nameof(PresetsViewModel.SaveCurrentText))
        {
            BuildMenu();
        }
    }

    /// <summary>
    /// Fills the menu: Save "current" (only when it has been edited), Save as…, then the presets (click to load), then
    /// a Delete submenu. Names are shown as plain text, so an underscore in one is not taken for an access key.
    /// </summary>
    private void BuildMenu()
    {
        if (_presets is not { } presets)
        {
            _items.Clear();
            return;
        }

        var items = new List<Control>();
        if (presets.CanSaveCurrent)
        {
            items.Add(PlainItem(presets.SaveCurrentText, presets.SaveCurrentCommand, name: "SaveCurrentPreset"));
        }

        items.Add(new MenuItem { Name = "SavePresetAs", Header = "Save _as…", Command = presets.SaveAsCommand });
        items.Add(new Separator());

        if (presets.Names.Count == 0)
        {
            var none = PlainItem("No saved presets", command: null, name: "NoPresets");
            none.IsEnabled = false;
            items.Add(none);
        }
        else
        {
            items.AddRange(presets.Names.Select(name => PlainItem(name, presets.LoadCommand, parameter: name)));
        }

        items.Add(new Separator());
        var delete = new MenuItem { Name = "DeletePresetMenu", Header = "_Delete", IsEnabled = presets.Names.Count > 0 };
        foreach (var name in presets.Names)
        {
            delete.Items.Add(PlainItem(name, presets.DeleteCommand, parameter: name));
        }

        items.Add(delete);
        _items.Clear();
        foreach (var item in items)
        {
            _items.Add(item);
        }
    }

    /// <summary>The button's menu (a flyout is not in the name scope, so it gets no generated field).</summary>
    private MenuFlyout Menu => (MenuFlyout)PresetsMenuButton.Flyout!;

    private static TextBlock Plain(string text) => new() { Text = text };

    /// <summary>A menu item showing <paramref name="text"/> as plain text, under that name for screen readers too.</summary>
    private static MenuItem PlainItem(string text, System.Windows.Input.ICommand? command, object? parameter = null, string? name = null)
    {
        var item = new MenuItem { Name = name, Header = Plain(text), Command = command, CommandParameter = parameter };
        AutomationProperties.SetName(item, text);
        return item;
    }
}
