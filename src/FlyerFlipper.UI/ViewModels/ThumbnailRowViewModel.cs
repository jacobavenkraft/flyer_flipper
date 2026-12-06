using Avalonia.Layout;

namespace FlyerFlipper.UI.ViewModels;

/// <summary>
/// One row of the thumbnail grid (a column in the horizontal layout). The grid virtualizes whole rows
/// (decision 30a), so only rows on screen have controls.
/// </summary>
public sealed class ThumbnailRowViewModel(int index, IReadOnlyList<ThumbnailItemViewModel> items, Orientation flow)
{
    /// <summary>Position of the row in the grid.</summary>
    public int Index { get; } = index;

    public IReadOnlyList<ThumbnailItemViewModel> Items { get; } = items;

    /// <summary>The direction the row's cells run: across a row, or down a column.</summary>
    public Orientation Flow { get; } = flow;
}
