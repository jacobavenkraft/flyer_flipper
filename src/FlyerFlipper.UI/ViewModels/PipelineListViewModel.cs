using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.UI.Processors;

namespace FlyerFlipper.UI.ViewModels;

/// <summary>One row of the pipeline list: a step's name, its on/off, and (made when first shown) its settings.</summary>
public sealed class PipelineStepItem : ObservableObject, IDisposable
{
    private readonly PipelineStep _step;
    private readonly Func<Control> _createSettings;
    private Control? _settings;

    public PipelineStepItem(PipelineStep step, Func<Control> createSettings)
    {
        _step = step;
        _createSettings = createSettings;
        _step.EnabledChanged += OnStepEnabledChanged;
    }

    public Guid StepId => _step.Id;

    public string Name => _step.DisplayName;

    /// <summary>The step's on/off (decision 32c), bound to the row's checkbox.</summary>
    public bool IsEnabled
    {
        get => _step.IsEnabled;
        set => _step.IsEnabled = value; // the step raises EnabledChanged, which notifies
    }

    /// <summary>The step's settings control. Made on first access, on the UI thread, since providers build Avalonia controls.</summary>
    public Control Settings => _settings ??= _createSettings();

    private void OnStepEnabledChanged(object? sender, EventArgs e) => OnPropertyChanged(nameof(IsEnabled));

    public void Dispose() => _step.EnabledChanged -= OnStepEnabledChanged;
}

/// <summary>
/// The pipeline list (decision 32d): one row per step in pipeline order, each with an on/off checkbox, and the
/// selected step's settings beside the list in the vertical layout or below it in the horizontal one. Steps
/// whose type is unavailable, or has no control provider, get no row. Rebuilt when the list of steps changes,
/// keeping the selected step.
/// </summary>
public sealed partial class PipelineListViewModel : ObservableObject, IDisposable
{
    private readonly PipelineSteps _steps;
    private readonly ILayoutModeService _layout;
    private readonly Dictionary<string, IProcessorControlProvider> _providers;
    private PipelineStepItem[] _items;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedItem))]
    [NotifyPropertyChangedFor(nameof(SelectedName))]
    [NotifyPropertyChangedFor(nameof(SelectedStepId))]
    private int _selectedIndex;

    public PipelineListViewModel(PipelineSteps steps, IEnumerable<IProcessorControlProvider> providers, ILayoutModeService layout)
    {
        _steps = steps;
        _layout = layout;
        _providers = providers.ToDictionary(static p => p.TypeId, StringComparer.Ordinal);
        _items = CreateItems();
        _steps.StepsChanged += OnStepsChanged;
        _layout.OrientationChanged += OnOrientationChanged;
    }

    public IReadOnlyList<PipelineStepItem> Items => _items;

    public bool HasItems => _items.Length > 0;

    /// <summary>The selected row, or null when there is none.</summary>
    public PipelineStepItem? SelectedItem => (uint)SelectedIndex < (uint)_items.Length ? _items[SelectedIndex] : null;

    /// <summary>Name of the selected step, or null when there is none.</summary>
    public string? SelectedName => SelectedItem?.Name;

    /// <summary>Id of the selected step, or null when there is none. Persisted (decision 32g).</summary>
    public Guid? SelectedStepId => SelectedItem?.StepId;

    /// <summary>
    /// Where the list sits beside its settings: to the left in the vertical layout, where the controls are wide
    /// and short, and on top in the horizontal one, where they are a narrow column (decision 32d).
    /// </summary>
    public Dock ListDock => _layout.Orientation == LayoutOrientation.Vertical ? Dock.Left : Dock.Top;

    /// <summary>The gap between the list and the settings, on whichever side the settings are.</summary>
    public Thickness ListMargin => _layout.Orientation == LayoutOrientation.Vertical ? new Thickness(0, 0, 16, 0) : new Thickness(0, 0, 0, 12);

    /// <summary>Selects the step's row; returns false (selection unchanged) if it has none.</summary>
    public bool SelectStep(Guid stepId) => Select(i => i.StepId == stepId);

    /// <summary>
    /// Selects the first row named <paramref name="name"/>; returns false (selection unchanged) if there is
    /// none. Restores the selection from settings written before version 2, which saved the tab's header.
    /// </summary>
    public bool SelectByName(string name) => Select(i => string.Equals(i.Name, name, StringComparison.Ordinal));

    /// <summary>Turns the selected step on or off: the list's Space key.</summary>
    [RelayCommand]
    private void ToggleSelected()
    {
        if (SelectedItem is { } item)
        {
            item.IsEnabled = !item.IsEnabled;
        }
    }

    private bool Select(Func<PipelineStepItem, bool> match)
    {
        var index = Array.FindIndex(_items, i => match(i));
        if (index < 0)
        {
            return false;
        }

        SelectedIndex = index;
        return true;
    }

    private PipelineStepItem[] CreateItems()
        => [.. _steps.Steps
            .Where(s => s.IsAvailable && _providers.ContainsKey(s.TypeId))
            .Select(s => new PipelineStepItem(s, () => _providers[s.TypeId].CreateControl(s.Instance!.Settings)))];

    private void OnStepsChanged(object? sender, EventArgs e)
    {
        var selected = SelectedStepId;
        var old = _items;
        _items = CreateItems();
        OnPropertyChanged(nameof(Items));
        OnPropertyChanged(nameof(HasItems));
        if (selected is not { } id || !SelectStep(id))
        {
            SelectedIndex = 0;
        }

        // Same index, different row: the bindings to the selection still need to hear about it.
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(SelectedItem)));
        OnPropertyChanged(nameof(SelectedName));
        OnPropertyChanged(nameof(SelectedStepId));
        DisposeAll(old);
    }

    private void OnOrientationChanged(object? sender, LayoutOrientation e)
    {
        OnPropertyChanged(nameof(ListDock));
        OnPropertyChanged(nameof(ListMargin));
    }

    private static void DisposeAll(IEnumerable<PipelineStepItem> items)
    {
        foreach (var item in items)
        {
            item.Dispose();
        }
    }

    public void Dispose()
    {
        _steps.StepsChanged -= OnStepsChanged;
        _layout.OrientationChanged -= OnOrientationChanged;
        DisposeAll(_items);
    }
}
