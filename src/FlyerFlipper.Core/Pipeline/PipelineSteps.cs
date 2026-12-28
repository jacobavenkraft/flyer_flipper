using System.Diagnostics;
using System.Text.Json;
using FlyerFlipper.Core.Settings;

namespace FlyerFlipper.Core.Pipeline;

/// <summary>
/// The user's pipeline: an ordered list of steps (decision 32a). It starts as the default pipeline, one
/// step per type id it is given, all off, and is replaced from settings at startup. Lives on the UI thread; the pipeline takes a snapshot of it to process with.
/// </summary>
public sealed class PipelineSteps : IDisposable
{
    private const string LegacyEnabledProperty = "enabled";

    private readonly Dictionary<string, IProcessorType> _types;
    private readonly string[] _defaultTypeIds;
    private PipelineStep[] _steps;

    /// <param name="types">The types steps can be made of.</param>
    /// <param name="defaultTypeIds">The default pipeline: a step of each of these types, in this order. All must be registered.</param>
    public PipelineSteps(IEnumerable<IProcessorType> types, IEnumerable<string> defaultTypeIds)
    {
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(defaultTypeIds);

        Types = [.. types];
        _types = new Dictionary<string, IProcessorType>(StringComparer.Ordinal);
        foreach (var type in Types)
        {
            if (!_types.TryAdd(type.TypeId, type))
            {
                throw new ArgumentException($"Processor type '{type.TypeId}' is registered twice.", nameof(types));
            }
        }

        _defaultTypeIds = [.. defaultTypeIds];
        if (Array.Find(_defaultTypeIds, id => !_types.ContainsKey(id)) is { } unknown)
        {
            throw new ArgumentException($"The default pipeline names '{unknown}', which is not registered.", nameof(defaultTypeIds));
        }

        _steps = [.. _defaultTypeIds.Select(id => new PipelineStep(Guid.NewGuid(), _types[id], _types[id].CreateInstance(), isEnabled: false))];
        Subscribe(_steps);
    }

    /// <summary>The registered processor types, in the order they were registered.</summary>
    public IReadOnlyList<IProcessorType> Types { get; }

    /// <summary>The steps, in processing order. Replaced as a whole (a new array), never changed in place.</summary>
    public IReadOnlyList<PipelineStep> Steps => _steps;

    /// <summary>Raised when the list of steps changes.</summary>
    public event EventHandler? StepsChanged;

    /// <summary>
    /// Raised when what the pipeline produces may have changed: the list of steps, a step turned on or off,
    /// or the settings of a step that is on. Editing a step that is off changes nothing it produces.
    /// </summary>
    public event EventHandler? OutputChanged;

    /// <summary>
    /// Raised when anything changes what would be saved: everything <see cref="OutputChanged"/> covers, and the
    /// settings of a step that is off or has no effect.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>Replaces the steps with saved ones (settings version 2, or a preset).</summary>
    public void Load(IEnumerable<PipelineStepSettings> saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        Replace(Build(saved));
    }

    /// <summary>
    /// The saved steps as <see cref="Capture"/> would give them back once loaded: each step's options go through its
    /// processor, which fills in what the file left out and drops what it does not know. Changes nothing.
    /// </summary>
    public IReadOnlyList<PipelineStepSettings> Normalize(IEnumerable<PipelineStepSettings> saved)
    {
        ArgumentNullException.ThrowIfNull(saved);
        var steps = Build(saved);
        try
        {
            return Capture(steps);
        }
        finally
        {
            foreach (var step in steps)
            {
                step.Dispose();
            }
        }
    }

    private PipelineStep[] Build(IEnumerable<PipelineStepSettings> saved)
    {
        var ids = new HashSet<Guid>();
        var steps = new List<PipelineStep>();
        foreach (var entry in saved)
        {
            if (entry is null || string.IsNullOrWhiteSpace(entry.Type))
            {
                Trace.WriteLine("Ignoring a saved pipeline step with no type.");
                continue;
            }

            // A hand-edited file could repeat an id or leave it out; every step needs its own.
            var id = entry.Id != Guid.Empty && ids.Add(entry.Id) ? entry.Id : NewId(ids);

            // Written before Slice 18b, on/off was part of the options.
            var enabled = entry.Enabled ?? LegacyEnabled(entry.Options);
            steps.Add(CreateStep(id, entry.Type, enabled, entry.Options, entry.Label));
        }

        return [.. steps];
    }

    /// <summary>
    /// Replaces the steps from a settings file written before version 2, where each processor had one set
    /// of settings keyed by its type id, with on/off inside them: the default pipeline, then a step for
    /// any other type in the file. One that is no longer registered is kept as an unavailable step.
    /// </summary>
    public void LoadLegacy(IReadOnlyDictionary<string, JsonElement>? processors)
    {
        processors ??= new Dictionary<string, JsonElement>();
        var ids = new HashSet<Guid>();
        var steps = new List<PipelineStep>();
        foreach (var typeId in _defaultTypeIds.Concat(processors.Keys.Except(_defaultTypeIds).Order(StringComparer.Ordinal)))
        {
            var options = processors.TryGetValue(typeId, out var saved) ? saved : default;
            steps.Add(CreateStep(NewId(ids), typeId, LegacyEnabled(options), options));
        }

        Replace([.. steps]);
    }

    /// <summary>
    /// Moves a step to <paramref name="index"/> (its position once moved), keeping every step as it is
    /// (decision 32e). Returns false, changing nothing, when there is no such step or it is already there.
    /// Raises <see cref="OutputChanged"/> only when the order of the steps that run changes: moving a step
    /// that is off, or past only steps that are off, gives the same images.
    /// </summary>
    public bool Move(Guid stepId, int index)
    {
        var from = IndexOf(stepId);
        if (from < 0 || from == index)
        {
            return false;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _steps.Length);

        var steps = _steps.ToList();
        var step = steps[from];
        steps.RemoveAt(from);
        steps.Insert(index, step);
        Commit([.. steps], added: null, removed: null);
        return true;
    }

    /// <summary>
    /// Adds a step of the registered type <paramref name="typeId"/> at <paramref name="index"/>, with that type's
    /// default options, turned on (decision 32f). Named after its type, numbered if the name is taken ("Warp 2").
    /// </summary>
    public PipelineStep Add(string typeId, int index)
    {
        ArgumentNullException.ThrowIfNull(typeId);
        if (!_types.TryGetValue(typeId, out var type))
        {
            throw new ArgumentException($"Processor type '{typeId}' is not registered.", nameof(typeId));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _steps.Length);

        var step = new PipelineStep(NewStepId(), type, type.CreateInstance(), isEnabled: true, NewLabel(type.DisplayName));
        Insert(step, index);
        return step;
    }

    /// <summary>
    /// Adds a copy of a step just after it: the same type, options and on/off, named like a new step of its type
    /// (decision 32f). Returns null, changing nothing, when there is no such step or its type is unavailable.
    /// </summary>
    public PipelineStep? Duplicate(Guid stepId)
    {
        var index = IndexOf(stepId);
        if (index < 0 || _steps[index] is not { Type: { } type } original)
        {
            return null;
        }

        var copy = CreateStep(NewStepId(), type.TypeId, original.IsEnabled, original.CaptureOptions(), NewLabel(type.DisplayName));
        Insert(copy, index + 1);
        return copy;
    }

    /// <summary>Removes a step and disposes it. Returns false, changing nothing, when there is no such step.</summary>
    public bool Remove(Guid stepId)
    {
        var index = IndexOf(stepId);
        if (index < 0)
        {
            return false;
        }

        var step = _steps[index];
        Commit([.. _steps[..index], .. _steps[(index + 1)..]], added: null, removed: step);
        return true;
    }

    private void Insert(PipelineStep step, int index)
        => Commit([.. _steps[..index], step, .. _steps[index..]], added: step, removed: null);

    private int IndexOf(Guid stepId) => Array.FindIndex(_steps, s => s.Id == stepId);

    private Guid NewStepId() => NewId([.. _steps.Select(static s => s.Id)]);

    /// <summary>
    /// A name for a new step of a type called <paramref name="typeName"/>: null (the type's name) when no step
    /// shows that name yet, else the type's name with the lowest free number from 2 ("Warp 2").
    /// </summary>
    private string? NewLabel(string typeName)
    {
        var taken = _steps.Select(static s => s.DisplayName).ToHashSet(StringComparer.Ordinal);
        if (!taken.Contains(typeName))
        {
            return null;
        }

        var number = 2;
        while (taken.Contains($"{typeName} {number}"))
        {
            number++;
        }

        return $"{typeName} {number}";
    }

    /// <summary>
    /// Puts in a changed list that keeps the existing steps (a move, an addition or a removal), then raises
    /// <see cref="StepsChanged"/>, <see cref="OutputChanged"/> when the steps that run (or their order) changed,
    /// and <see cref="Changed"/>. A removed step is disposed last, once nothing refers to it.
    /// </summary>
    private void Commit(PipelineStep[] steps, PipelineStep? added, PipelineStep? removed)
    {
        var running = Running(_steps);
        if (removed is not null)
        {
            Unsubscribe([removed]);
        }

        _steps = steps;
        if (added is not null)
        {
            Subscribe([added]);
        }

        StepsChanged?.Invoke(this, EventArgs.Empty);
        if (!running.SequenceEqual(Running(steps)))
        {
            OutputChanged?.Invoke(this, EventArgs.Empty);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        removed?.Dispose();

        static PipelineStep[] Running(PipelineStep[] steps) => Array.FindAll(steps, static s => s.Runs);
    }

    /// <summary>The steps as they would be saved.</summary>
    public IReadOnlyList<PipelineStepSettings> Capture() => Capture(_steps);

    private static PipelineStepSettings[] Capture(PipelineStep[] steps)
        => [.. steps.Select(static s => new PipelineStepSettings(s.Id, s.TypeId, s.IsEnabled, s.CaptureOptions(), s.Label))];

    /// <summary>
    /// On/off as saved before Slice 18b: the options' own <c>enabled</c>. Missing, or not a boolean, is off.
    /// The processors ignore the property once it is there, and stop writing it.
    /// </summary>
    private static bool LegacyEnabled(JsonElement options)
        => options.ValueKind == JsonValueKind.Object
            && options.TryGetProperty(LegacyEnabledProperty, out var enabled)
            && enabled.ValueKind == JsonValueKind.True;

    private PipelineStep CreateStep(Guid id, string typeId, bool enabled, JsonElement options, string? label = null)
    {
        if (!_types.TryGetValue(typeId, out var type))
        {
            Trace.WriteLine($"Keeping saved step '{typeId}', whose processor type is not available.");
            return new PipelineStep(id, typeId, enabled, options, label);
        }

        var instance = type.CreateInstance();
        if (options.ValueKind != JsonValueKind.Undefined && !instance.Processor.TryApplySettingsJson(options.GetRawText()))
        {
            Trace.WriteLine($"Ignoring invalid saved settings for '{typeId}'.");
        }

        return new PipelineStep(id, type, instance, enabled, label);
    }

    private static Guid NewId(HashSet<Guid> taken)
    {
        Guid id;
        do
        {
            id = Guid.NewGuid();
        }
        while (!taken.Add(id));

        return id;
    }

    private void Replace(PipelineStep[] steps)
    {
        var old = _steps;
        Unsubscribe(old);
        _steps = steps;
        Subscribe(steps);
        StepsChanged?.Invoke(this, EventArgs.Empty);
        OutputChanged?.Invoke(this, EventArgs.Empty);
        Changed?.Invoke(this, EventArgs.Empty);
        foreach (var step in old)
        {
            step.Dispose();
        }
    }

    private void Subscribe(IEnumerable<PipelineStep> steps)
    {
        foreach (var step in steps)
        {
            step.EnabledChanged += OnStepEnabledChanged;
            step.LabelChanged += OnStepLabelChanged;
            if (step.Instance is { } instance)
            {
                instance.Processor.SettingsChanged += OnStepOutputChanged;
                instance.Settings.Changed += OnStepSettingsChanged;
            }
        }
    }

    private void Unsubscribe(IEnumerable<PipelineStep> steps)
    {
        foreach (var step in steps)
        {
            step.EnabledChanged -= OnStepEnabledChanged;
            step.LabelChanged -= OnStepLabelChanged;
            if (step.Instance is { } instance)
            {
                instance.Processor.SettingsChanged -= OnStepOutputChanged;
                instance.Settings.Changed -= OnStepSettingsChanged;
            }
        }
    }

    private void OnStepEnabledChanged(object? sender, EventArgs e)
    {
        OutputChanged?.Invoke(this, EventArgs.Empty);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnStepLabelChanged(object? sender, EventArgs e) => Changed?.Invoke(this, EventArgs.Empty);

    private void OnStepSettingsChanged(object? sender, EventArgs e) => Changed?.Invoke(this, EventArgs.Empty);

    private void OnStepOutputChanged(object? sender, EventArgs e)
    {
        if (Array.Find(_steps, s => ReferenceEquals(s.Instance?.Processor, sender)) is { IsEnabled: true })
        {
            OutputChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose()
    {
        Unsubscribe(_steps);
        foreach (var step in _steps)
        {
            step.Dispose();
        }
    }
}
