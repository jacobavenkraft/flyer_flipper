using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace FlyerFlipper.UI.Views;

/// <summary>
/// One row of thumbnail cells that keeps its cell controls when it is given a different row (decision 30i).
/// </summary>
/// <remarks>
/// The grid's virtualizing panel reuses row containers as rows scroll in and out. An <see cref="ItemsControl"/>
/// per row would throw its cells away and build new ones each time, and that churn of controls was what set
/// off a collection about once a second while scrolling. Here each cell is built once from
/// <see cref="ItemTemplate"/> and afterwards only gets a new <see cref="StyledElement.DataContext"/>. Cells
/// are added or removed only when the number of items changes (the last row can be shorter).
/// </remarks>
public sealed class ThumbnailRowPanel : StackPanel
{
    public static readonly StyledProperty<IReadOnlyList<object>?> ItemsProperty =
        AvaloniaProperty.Register<ThumbnailRowPanel, IReadOnlyList<object>?>(nameof(Items));

    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<ThumbnailRowPanel, IDataTemplate?>(nameof(ItemTemplate));

    /// <summary>The items shown, one cell each, in order.</summary>
    public IReadOnlyList<object>? Items
    {
        get => GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    /// <summary>Builds a cell. Cells take their item as their data context.</summary>
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ItemTemplateProperty)
        {
            Children.Clear(); // cells from another template cannot be reused
            UpdateCells();
        }
        else if (change.Property == ItemsProperty)
        {
            UpdateCells();
        }
    }

    private void UpdateCells()
    {
        var items = Items;
        var template = ItemTemplate;
        var count = template is null || items is null ? 0 : items.Count;

        if (Children.Count > count)
        {
            Children.RemoveRange(count, Children.Count - count);
        }

        for (var i = 0; i < count; i++)
        {
            var item = items![i];
            if (i < Children.Count)
            {
                Children[i].DataContext = item;
                continue;
            }

            var cell = template!.Build(item) ?? new Panel();
            cell.DataContext = item; // before it joins the tree, so its bindings start on the right item
            Children.Add(cell);
        }
    }
}
