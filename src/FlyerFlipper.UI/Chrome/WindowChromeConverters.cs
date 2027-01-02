using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace FlyerFlipper.UI.Chrome;

/// <summary><see cref="WindowChromeRules"/> for use in XAML bindings.</summary>
public static class WindowChromeConverters
{
    /// <summary><see cref="WindowChromeRules.IsEnlarged"/>, from a window's WindowState.</summary>
    public static readonly IValueConverter IsEnlarged = new FuncValueConverter<WindowState, bool>(WindowChromeRules.IsEnlarged);

    /// <summary>
    /// <see cref="WindowChromeRules.ShowsResizeGrips"/>, from a window's WindowState and CanResize, in that order.
    /// False until both are known.
    /// </summary>
    public static readonly IMultiValueConverter ShowsResizeGrips = new FuncMultiValueConverter<object?, bool>(
        static values => values.ToArray() is [WindowState state, bool canResize] && WindowChromeRules.ShowsResizeGrips(state, canResize));
}
