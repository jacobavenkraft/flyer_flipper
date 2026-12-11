using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.UI.Processors;

namespace FlyerFlipper.UI.ViewModels;

/// <summary>One processor settings tab: a pipeline step's settings.</summary>
public sealed record ProcessorTab(Guid StepId, string Header, Control Content);

/// <summary>
/// Builds the processor tab strip, one tab per pipeline step in pipeline order (decision 32a), each with the
/// settings control its type's <see cref="IProcessorControlProvider"/> makes. Steps whose type is unavailable,
/// or has no provider, get no tab. Rebuilt when the list of steps changes, keeping the selected step.
/// </summary>
public sealed partial class ProcessorTabHostViewModel : ObservableObject, IDisposable
{
    private readonly PipelineSteps _steps;
    private readonly Dictionary<string, IProcessorControlProvider> _providers;
    private PipelineStep[] _tabSteps = [];
    private IReadOnlyList<ProcessorTab>? _tabs;

    [ObservableProperty]
    private int _selectedIndex;

    public ProcessorTabHostViewModel(PipelineSteps steps, IEnumerable<IProcessorControlProvider> providers)
    {
        _steps = steps;
        _providers = providers.ToDictionary(static p => p.TypeId, StringComparer.Ordinal);
        _tabSteps = TabSteps();
        _steps.StepsChanged += OnStepsChanged;
    }

    /// <summary>Created on first access (on the UI thread), since providers build Avalonia controls.</summary>
    public IReadOnlyList<ProcessorTab> Tabs
        => _tabs ??= _tabSteps
            .Select(s => new ProcessorTab(s.Id, s.DisplayName, _providers[s.TypeId].CreateControl(s.Instance!.Settings)))
            .ToArray();

    public bool HasTabs => _tabSteps.Length > 0;

    /// <summary>Header of the selected tab, or null when there is none.</summary>
    public string? SelectedHeader => SelectedStep?.DisplayName;

    /// <summary>Id of the selected tab's step, or null when there is none. Persisted (decision 32g).</summary>
    public Guid? SelectedStepId => SelectedStep?.Id;

    private PipelineStep? SelectedStep => (uint)SelectedIndex < (uint)_tabSteps.Length ? _tabSteps[SelectedIndex] : null;

    /// <summary>Selects the step's tab; returns false (selection unchanged) if it has none.</summary>
    public bool SelectStep(Guid stepId) => Select(s => s.Id == stepId);

    /// <summary>
    /// Selects the first tab with <paramref name="header"/>; returns false (selection unchanged) if there is
    /// none. Restores the selection from settings written before version 2, which saved the header.
    /// </summary>
    public bool SelectTab(string header) => Select(s => string.Equals(s.DisplayName, header, StringComparison.Ordinal));

    private bool Select(Func<PipelineStep, bool> match)
    {
        var index = Array.FindIndex(_tabSteps, s => match(s));
        if (index < 0)
        {
            return false;
        }

        SelectedIndex = index;
        return true;
    }

    private PipelineStep[] TabSteps()
        => [.. _steps.Steps.Where(s => s.IsAvailable && _providers.ContainsKey(s.TypeId))];

    private void OnStepsChanged(object? sender, EventArgs e)
    {
        var selected = SelectedStepId;
        _tabSteps = TabSteps();
        _tabs = null;
        OnPropertyChanged(nameof(Tabs));
        OnPropertyChanged(nameof(HasTabs));
        if (selected is not { } id || !SelectStep(id))
        {
            SelectedIndex = 0;
        }
    }

    public void Dispose() => _steps.StepsChanged -= OnStepsChanged;
}
