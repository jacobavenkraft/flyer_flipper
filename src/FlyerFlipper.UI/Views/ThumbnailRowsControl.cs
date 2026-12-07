using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.UI.Views;

/// <summary>
/// The thumbnail grid's rows (decision 30i). Each row's container is a <see cref="ThumbnailRowPanel"/>, so
/// when the virtualizing panel reuses a container for another row, its cells are reused too.
/// </summary>
/// <remarks>
/// With an item template instead, Avalonia clears a reused container's content and builds the template
/// again, rebuilding every cell of every row that scrolls into view.
/// </remarks>
public sealed class ThumbnailRowsControl : ItemsControl
{
    public static readonly StyledProperty<IDataTemplate?> CellTemplateProperty =
        AvaloniaProperty.Register<ThumbnailRowsControl, IDataTemplate?>(nameof(CellTemplate));

    private static readonly object RowRecycleKey = new();

    /// <summary>Builds one cell; cells take their <see cref="ThumbnailItemViewModel"/> as their data context.</summary>
    public IDataTemplate? CellTemplate
    {
        get => GetValue(CellTemplateProperty);
        set => SetValue(CellTemplateProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(ItemsControl);

    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = RowRecycleKey;
        return true;
    }

    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
        => new ThumbnailRowPanel();

    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        if (container is ThumbnailRowPanel panel && item is ThumbnailRowViewModel row)
        {
            panel.DataContext = row;
            panel.Orientation = row.Flow;
            panel.ItemTemplate = CellTemplate;
            panel.Items = row.Items;
            return;
        }

        base.PrepareContainerForItemOverride(container, item, index);
    }

    protected override void ClearContainerForItemOverride(Control container)
    {
        // Keep the row's cells for its next row; only the items they show change.
        if (container is not ThumbnailRowPanel)
        {
            base.ClearContainerForItemOverride(container);
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CellTemplateProperty)
        {
            foreach (var panel in GetRealizedContainers().OfType<ThumbnailRowPanel>())
            {
                panel.ItemTemplate = CellTemplate;
            }
        }
    }
}
