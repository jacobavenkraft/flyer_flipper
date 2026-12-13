using System.Diagnostics;
using System.Text.Json;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Settings;

namespace FlyerFlipper.Core.Presets;

/// <summary>
/// Named presets over the pipeline's steps (decision 32i): save as, load (replaces the steps at once), delete,
/// and which preset is current: the last one loaded or saved, remembered across restarts, with whether the
/// steps have been edited since. Lives on the UI thread, like <see cref="PipelineSteps"/>.
/// </summary>
public sealed class PipelinePresets : IDisposable
{
    private readonly PipelineSteps _steps;
    private readonly IPresetStore _store;

    /// <summary>The current preset's steps as captured when it was loaded or saved; null when there is none.</summary>
    private IReadOnlyList<PipelineStepSettings>? _baseline;

    public PipelinePresets(PipelineSteps steps, IPresetStore store)
    {
        _steps = steps;
        _store = store;
        _steps.Changed += OnStepsChanged;
    }

    /// <summary>The preset last loaded or saved, or null.</summary>
    public string? CurrentName { get; private set; }

    /// <summary>True when the steps differ from <see cref="CurrentName"/>'s (ids aside: only what a step is and does).</summary>
    public bool IsModified { get; private set; }

    /// <summary>Raised when <see cref="CurrentName"/> or <see cref="IsModified"/> changes.</summary>
    public event EventHandler? CurrentChanged;

    /// <summary>The saved presets' names, sorted.</summary>
    public IReadOnlyList<string> Names() => _store.List();

    /// <summary>The saved preset whose name matches <paramref name="name"/> ignoring case, or null.</summary>
    public string? Find(string name)
    {
        var clean = PresetNames.Clean(name);
        return Names().FirstOrDefault(n => string.Equals(n, clean, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Replaces the steps with preset <paramref name="name"/>'s, which becomes current.</summary>
    /// <exception cref="PresetLoadException">The preset is missing or damaged; the steps are unchanged.</exception>
    public void Load(string name)
    {
        var saved = _store.Load(name);
        _steps.Load(saved);
        SetCurrent(Find(name) ?? name, _steps.Capture());
    }

    /// <summary>Saves the steps as preset <paramref name="name"/> (replacing one of that name), which becomes current.</summary>
    /// <exception cref="ArgumentException">The name is not allowed (<see cref="PresetNames.Problem"/>).</exception>
    /// <exception cref="IOException">The preset could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The preset could not be written.</exception>
    public void Save(string name)
    {
        if (PresetNames.Problem(name) is { } problem)
        {
            throw new ArgumentException(problem, nameof(name));
        }

        var clean = PresetNames.Clean(name);
        var steps = _steps.Capture();
        _store.Save(clean, steps);
        SetCurrent(clean, steps);
    }

    /// <summary>Deletes preset <paramref name="name"/>; if it was current, no preset is current any more.</summary>
    /// <exception cref="IOException">The preset could not be deleted.</exception>
    /// <exception cref="UnauthorizedAccessException">The preset could not be deleted.</exception>
    public void Delete(string name)
    {
        _store.Delete(name);
        if (string.Equals(CurrentName, PresetNames.Clean(name), StringComparison.OrdinalIgnoreCase))
        {
            SetCurrent(null, null);
        }
    }

    /// <summary>
    /// At startup, after the steps are restored: makes <paramref name="name"/> current again, compared against its
    /// file, so the edited mark is right. A preset that is gone or damaged is simply no longer current.
    /// </summary>
    public void Restore(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            SetCurrent(null, null);
            return;
        }

        try
        {
            SetCurrent(Find(name) ?? PresetNames.Clean(name), _steps.Normalize(_store.Load(name)));
        }
        catch (PresetLoadException ex)
        {
            Trace.WriteLine($"The current preset '{name}' could not be read; no preset is current. {ex.Message}");
            SetCurrent(null, null);
        }
    }

    private void SetCurrent(string? name, IReadOnlyList<PipelineStepSettings>? baseline)
    {
        _baseline = baseline;
        var modified = baseline is not null && !SameSteps(baseline, _steps.Capture());
        if (string.Equals(CurrentName, name, StringComparison.Ordinal) && IsModified == modified)
        {
            return;
        }

        CurrentName = name;
        IsModified = modified;
        CurrentChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnStepsChanged(object? sender, EventArgs e)
    {
        if (_baseline is null)
        {
            return;
        }

        var modified = !SameSteps(_baseline, _steps.Capture());
        if (modified != IsModified)
        {
            IsModified = modified;
            CurrentChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The same steps in the same order: type, on/off, name and options alike. Ids don't count.</summary>
    internal static bool SameSteps(IReadOnlyList<PipelineStepSettings> a, IReadOnlyList<PipelineStepSettings> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        for (var i = 0; i < a.Count; i++)
        {
            if (!string.Equals(a[i].Type, b[i].Type, StringComparison.Ordinal)
                || (a[i].Enabled ?? false) != (b[i].Enabled ?? false)
                || !string.Equals(a[i].Label, b[i].Label, StringComparison.Ordinal)
                || !SameOptions(a[i].Options, b[i].Options))
            {
                return false;
            }
        }

        return true;
    }

    private static bool SameOptions(JsonElement a, JsonElement b)
        => a.ValueKind == JsonValueKind.Undefined || b.ValueKind == JsonValueKind.Undefined
            ? a.ValueKind == b.ValueKind
            : JsonElement.DeepEquals(a, b);

    public void Dispose() => _steps.Changed -= OnStepsChanged;
}
