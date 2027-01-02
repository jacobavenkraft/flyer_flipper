using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.UI.Processors;

namespace FlyerFlipper.UI.ViewModels;

/// <summary>
/// One row of the pipeline list: a step's name, its on/off, and (made when first shown) its settings. The name
/// can be edited in place (decision 32f): <see cref="BeginRename"/> shows an edit box holding
/// <see cref="EditName"/>, which <see cref="CommitRename"/> gives the step and <see cref="CancelRename"/> drops.
/// </summary>
public sealed partial class PipelineStepItem : ObservableObject, IDisposable
{
    private readonly PipelineStep _step;
    private readonly Func<Control> _createSettings;
    private readonly Action? _editingChanged;
    private Control? _settings;

    /// <summary>True while the row's name is an edit box.</summary>
    [ObservableProperty]
    private bool _isEditing;

    /// <summary>The name being typed while <see cref="IsEditing"/>.</summary>
    [ObservableProperty]
    private string _editName = string.Empty;

    public PipelineStepItem(PipelineStep step, Func<Control> createSettings, Action? editingChanged = null)
    {
        _step = step;
        _createSettings = createSettings;
        _editingChanged = editingChanged;
        _step.EnabledChanged += OnStepEnabledChanged;
        _step.LabelChanged += OnStepLabelChanged;
    }

    /// <summary>The step this row shows.</summary>
    public PipelineStep Step => _step;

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

    /// <summary>Shows the edit box, starting from the current name.</summary>
    public void BeginRename()
    {
        EditName = Name;
        IsEditing = true;
    }

    /// <summary>Gives the step the typed name; blank, or the type's own name, goes back to the type's name.</summary>
    [RelayCommand]
    public void CommitRename()
    {
        if (!IsEditing)
        {
            return;
        }

        IsEditing = false;
        _step.Label = EditName;
    }

    /// <summary>Hides the edit box, keeping the name as it was.</summary>
    [RelayCommand]
    public void CancelRename() => IsEditing = false;

    partial void OnIsEditingChanged(bool value) => _editingChanged?.Invoke();

    private void OnStepEnabledChanged(object? sender, EventArgs e) => OnPropertyChanged(nameof(IsEnabled));

    private void OnStepLabelChanged(object? sender, EventArgs e) => OnPropertyChanged(nameof(Name));

    public void Dispose()
    {
        _step.EnabledChanged -= OnStepEnabledChanged;
        _step.LabelChanged -= OnStepLabelChanged;

        // The panel's own view model was made for this step, so nobody else ends it. A panel without one has inherited
        // the list's, which is not this step's to dispose.
        if (_settings is not null && _settings.IsSet(StyledElement.DataContextProperty))
        {
            (_settings.DataContext as IDisposable)?.Dispose();
        }
    }
}

/// <summary>A processor type in the Add menu: its name, and the command that adds a step of it.</summary>
public sealed record AddStepOption(string Name, IRelayCommand Command);

/// <summary>
/// The pipeline list (decision 32d): one row per step in pipeline order, each with an on/off checkbox, and the
/// selected step's settings beside the list in the vertical layout or below it in the horizontal one. Steps
/// whose type is unavailable, or has no control provider, get no row. Rebuilt when the list of steps changes,
/// keeping the selected step and the rows of steps still there. Up/down move the selected step (decision 32e);
/// steps can be added, duplicated, removed and renamed (decision 32f).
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
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveDownCommand))]
    [NotifyCanExecuteChangedFor(nameof(DuplicateSelectedCommand))]
    [NotifyCanExecuteChangedFor(nameof(RemoveSelectedCommand))]
    [NotifyCanExecuteChangedFor(nameof(RenameSelectedCommand))]
    private int _selectedIndex;

    /// <summary>Set while adding: the rebuild selects the new row.</summary>
    private bool _selectAdded;

    /// <summary>Set while removing: if the selected step is gone, the rebuild selects the row now at this index.</summary>
    private int? _selectIndexIfGone;

    public PipelineListViewModel(PipelineSteps steps, IEnumerable<IProcessorControlProvider> providers, ILayoutModeService layout)
    {
        _steps = steps;
        _layout = layout;
        _providers = providers.ToDictionary(static p => p.TypeId, StringComparer.Ordinal);
        _items = CreateItems([]);
        AddOptions = [.. _steps.Types
            .Where(t => _providers.ContainsKey(t.TypeId))
            .Select(t => new AddStepOption(t.DisplayName, new RelayCommand(() => AddStep(t.TypeId))))];
        _steps.StepsChanged += OnStepsChanged;
        _layout.OrientationChanged += OnOrientationChanged;
    }

    public IReadOnlyList<PipelineStepItem> Items => _items;

    public bool HasItems => _items.Length > 0;

    /// <summary>The Add menu: every type with a settings view, in registration order (decision 32f).</summary>
    public IReadOnlyList<AddStepOption> AddOptions { get; }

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

    /// <summary>
    /// True while a row's name is being edited. The list's commands are off meanwhile, so its keys (Space,
    /// Delete, Ctrl+D, Ctrl+Up/Down, which Avalonia's key bindings act on even when the edit box has handled
    /// them) edit the name instead of toggling, removing, duplicating or moving the step.
    /// </summary>
    public bool IsRenaming => Array.Exists(_items, static i => i.IsEditing);

    /// <summary>Turns the selected step on or off: the list's Space key.</summary>
    [RelayCommand(CanExecute = nameof(IsNotRenaming))]
    private void ToggleSelected()
    {
        if (SelectedItem is { } item)
        {
            item.IsEnabled = !item.IsEnabled;
        }
    }

    /// <summary>
    /// Adds a step of <paramref name="typeId"/> just after the selected one (at the end when nothing is selected),
    /// turned on, and selects it (decision 32f).
    /// </summary>
    public void AddStep(string typeId)
    {
        var index = SelectedItem is { } item ? IndexInSteps(item.Step) + 1 : _steps.Steps.Count;
        _selectAdded = true;
        try
        {
            _steps.Add(typeId, index);
        }
        finally
        {
            _selectAdded = false;
        }
    }

    /// <summary>Copies the selected step just below it and selects the copy (Ctrl+D): decision 32f.</summary>
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void DuplicateSelected()
    {
        if (SelectedItem is not { } item)
        {
            return;
        }

        _selectAdded = true;
        try
        {
            _steps.Duplicate(item.StepId);
        }
        finally
        {
            _selectAdded = false;
        }
    }

    /// <summary>Removes the selected step at once and selects the row that takes its place (Delete): decision 32f.</summary>
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void RemoveSelected()
    {
        if (SelectedItem is not { } item)
        {
            return;
        }

        _selectIndexIfGone = SelectedIndex;
        try
        {
            _steps.Remove(item.StepId);
        }
        finally
        {
            _selectIndexIfGone = null;
        }
    }

    /// <summary>Starts renaming the selected step in place (F2, or a double-click): decision 32f.</summary>
    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void RenameSelected() => SelectedItem?.BeginRename();

    private bool HasSelection() => SelectedItem is not null && !IsRenaming;

    private bool IsNotRenaming() => !IsRenaming;

    /// <summary>Moves the selected step above the row before it (Ctrl+Up): decision 32e.</summary>
    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp() => MoveSelectedBeside(SelectedIndex - 1);

    /// <summary>Moves the selected step below the row after it (Ctrl+Down): decision 32e.</summary>
    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown() => MoveSelectedBeside(SelectedIndex + 1);

    /// <summary>
    /// Moves the row at <paramref name="from"/> so it ends up at row <paramref name="to"/> (a drag and drop, decision
    /// 32e), and selects it. Steps without a row are skipped over, as with up/down. Returns false, changing nothing,
    /// for a row that isn't there, a move to its own place, or while a row is being renamed.
    /// </summary>
    public bool MoveRow(int from, int to)
    {
        if (IsRenaming || from == to || (uint)from >= (uint)_items.Length || (uint)to >= (uint)_items.Length)
        {
            return false;
        }

        var item = _items[from];
        _steps.Move(item.StepId, IndexInSteps(_items[to].Step));
        SelectStep(item.StepId);
        return true;
    }

    /// <summary>Moves a row that was dragged to a new place: decision 32e.</summary>
    [RelayCommand(CanExecute = nameof(IsNotRenaming))]
    private void DropRow(RowMove move) => MoveRow(move.From, move.To);

    private bool CanMoveUp() => HasSelection() && SelectedIndex > 0;

    private bool CanMoveDown() => HasSelection() && SelectedIndex < _items.Length - 1;

    /// <summary>
    /// Moves the selected step to where the row at <paramref name="neighbour"/> is, which puts it on that row's
    /// far side. Steps without a row (unavailable types) are skipped over, so one press always passes one row.
    /// </summary>
    private void MoveSelectedBeside(int neighbour)
    {
        if (SelectedItem is not { } item || (uint)neighbour >= (uint)_items.Length)
        {
            return;
        }

        _steps.Move(item.StepId, IndexInSteps(_items[neighbour].Step)); // StepsChanged rebuilds the rows and keeps this one selected
    }

    /// <summary>Where <paramref name="step"/> is in the whole list of steps, rowless ones included.</summary>
    private int IndexInSteps(PipelineStep step)
    {
        var steps = _steps.Steps;
        for (var i = 0; i < steps.Count; i++)
        {
            if (ReferenceEquals(steps[i], step))
            {
                return i;
            }
        }

        return -1;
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

    /// <summary>
    /// One row per step that has a row, in list order, reusing the rows in <paramref name="reuse"/> for steps
    /// they already show, so a step keeps its settings control (and anything typed in it) when it moves.
    /// </summary>
    private PipelineStepItem[] CreateItems(IReadOnlyCollection<PipelineStepItem> reuse)
        => [.. _steps.Steps
            .Where(s => s.IsAvailable && _providers.ContainsKey(s.TypeId))
            .Select(s => reuse.FirstOrDefault(i => ReferenceEquals(i.Step, s))
                ?? new PipelineStepItem(s, () => _providers[s.TypeId].CreateControl(s.Instance!.Settings), NotifyCommands))];

    private void OnStepsChanged(object? sender, EventArgs e)
    {
        var selected = SelectedStepId;
        var old = _items;
        _items = CreateItems(old);
        OnPropertyChanged(nameof(Items));
        OnPropertyChanged(nameof(HasItems));
        var added = _selectAdded ? Array.Find(_items, i => !old.Contains(i)) : null;
        if (added is not null)
        {
            SelectedIndex = Array.IndexOf(_items, added);
        }
        else if (selected is not { } id || !SelectStep(id))
        {
            SelectedIndex = _selectIndexIfGone is { } index ? Math.Clamp(index, 0, Math.Max(0, _items.Length - 1)) : 0;
        }

        // Same index, different row: the bindings to the selection still need to hear about it.
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(SelectedItem)));
        OnPropertyChanged(nameof(SelectedName));
        OnPropertyChanged(nameof(SelectedStepId));
        NotifyCommands();
        DisposeAll(old.Except(_items));
    }

    private void NotifyCommands()
    {
        OnPropertyChanged(nameof(IsRenaming));
        ToggleSelectedCommand.NotifyCanExecuteChanged();
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
        DuplicateSelectedCommand.NotifyCanExecuteChanged();
        RemoveSelectedCommand.NotifyCanExecuteChanged();
        RenameSelectedCommand.NotifyCanExecuteChanged();
        DropRowCommand.NotifyCanExecuteChanged();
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
