using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace FlyerFlipper.UI.Views;

/// <summary>
/// An indeterminate progress bar that exists only while <see cref="IsActive"/> (decision 30i).
/// </summary>
/// <remarks>
/// Every grid cell needs a progress bar while its thumbnail loads, but a <see cref="ProgressBar"/> brings a
/// template of several visuals, and an indeterminate one animates even when hidden. Creating it on demand
/// leaves loaded cells with no progress bar at all.
/// </remarks>
public sealed class LoadingIndicator : Decorator
{
    public static readonly StyledProperty<bool> IsActiveProperty =
        AvaloniaProperty.Register<LoadingIndicator, bool>(nameof(IsActive));

    public static readonly StyledProperty<double> ProgressBarWidthProperty =
        AvaloniaProperty.Register<LoadingIndicator, double>(nameof(ProgressBarWidth), 80);

    /// <summary>Whether the progress bar is shown (and exists).</summary>
    public bool IsActive
    {
        get => GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public double ProgressBarWidth
    {
        get => GetValue(ProgressBarWidthProperty);
        set => SetValue(ProgressBarWidthProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsActiveProperty)
        {
            Child = IsActive
                ? new ProgressBar
                {
                    IsIndeterminate = true,
                    Width = ProgressBarWidth,
                    MinWidth = 0,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                }
                : null;
        }
        else if (change.Property == ProgressBarWidthProperty && Child is ProgressBar bar)
        {
            bar.Width = ProgressBarWidth;
        }
    }
}
