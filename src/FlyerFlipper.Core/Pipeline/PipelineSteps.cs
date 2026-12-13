using System.Diagnostics;
using System.Text.Json;
using FlyerFlipper.Core.Settings;

namespace FlyerFlipper.Core.Pipeline;

/// <summary>
/// The user's pipeline: an ordered list of steps (decision 32a). It starts as the default pipeline, one
/// step per registered type in <see cref="IProcessorType.DefaultOrder"/>, all off, and is replaced from
/// settings at startup. Lives on the UI thread; the pipeline takes a snapshot of it to process with.
/// </summary>
public sealed class PipelineSteps : IDisposable
{
    private const string LegacyEnabledProperty = "enabled";

    private readonly Dictionary<string, IProcessorType> _types;
    private PipelineStep[] _steps;

    public PipelineSteps(IEnumerable<IProcessorType> types)
    {
        ArgumentNullException.ThrowIfNull(types);

        // OrderBy is stable, so equal orders keep registration order.
        Types = types.OrderBy(static t => t.DefaultOrder).ToArray();
        _types = new Dictionary<string, IProcessorType>(StringComparer.Ordinal);
        foreach (var type in Types)
        {
            if (!_types.TryAdd(type.TypeId, type))
            {
                throw new ArgumentException($"Processor type '{type.TypeId}' is registered twice.", nameof(types));
            }
        }

        _steps = [.. Types.Select(static t => new PipelineStep(Guid.NewGuid(), t, t.CreateInstance(), isEnabled: false))];
        Subscribe(_steps);
    }

    /// <summary>The registered processor types, in default order.</summary>
    public IReadOnlyList<IProcessorType> Types { get; }

    /// <summary>The steps, in processing order. Replaced as a whole, never changed in place.</summary>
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
    /// settings of a step that is off.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>Replaces the steps with saved ones (settings version 2).</summary>
    public void Load(IEnumerable<PipelineStepSettings> saved)
    {
        ArgumentNullException.ThrowIfNull(saved);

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
            steps.Add(CreateStep(id, entry.Type, enabled, entry.Options));
        }

        Replace([.. steps]);
    }

    /// <summary>
    /// Replaces the steps from a settings file written before version 2, where each processor had one set
    /// of settings keyed by its type id, with on/off inside them: one step per registered type in default
    /// order, then entries for types no longer registered, kept as unavailable steps.
    /// </summary>
    public void LoadLegacy(IReadOnlyDictionary<string, JsonElement>? processors)
    {
        processors ??= new Dictionary<string, JsonElement>();
        var ids = new HashSet<Guid>();
        var steps = new List<PipelineStep>();
        foreach (var type in Types)
        {
            var options = processors.TryGetValue(type.TypeId, out var saved) ? saved : default;
            steps.Add(CreateStep(NewId(ids), type.TypeId, LegacyEnabled(options), options));
        }

        foreach (var (typeId, options) in processors.Where(p => !_types.ContainsKey(p.Key)).OrderBy(static p => p.Key, StringComparer.Ordinal))
        {
            steps.Add(new PipelineStep(NewId(ids), typeId, LegacyEnabled(options), options));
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
        var from = Array.FindIndex(_steps, s => s.Id == stepId);
        if (from < 0 || from == index)
        {
            return false;
        }

        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _steps.Length);

        var running = Running(_steps);
        var steps = _steps.ToList();
        var step = steps[from];
        steps.RemoveAt(from);
        steps.Insert(index, step);
        _steps = [.. steps];

        StepsChanged?.Invoke(this, EventArgs.Empty);
        if (!running.SequenceEqual(Running(_steps)))
        {
            OutputChanged?.Invoke(this, EventArgs.Empty);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;

        static PipelineStep[] Running(PipelineStep[] steps) => Array.FindAll(steps, static s => s.Runs);
    }

    /// <summary>The steps as they would be saved.</summary>
    public IReadOnlyList<PipelineStepSettings> Capture()
        => [.. _steps.Select(static s => new PipelineStepSettings(s.Id, s.TypeId, s.IsEnabled, s.CaptureOptions()))];

    /// <summary>
    /// On/off as saved before Slice 18b: the options' own <c>enabled</c>. Missing, or not a boolean, is off.
    /// The processors ignore the property once it is there, and stop writing it.
    /// </summary>
    private static bool LegacyEnabled(JsonElement options)
        => options.ValueKind == JsonValueKind.Object
            && options.TryGetProperty(LegacyEnabledProperty, out var enabled)
            && enabled.ValueKind == JsonValueKind.True;

    private PipelineStep CreateStep(Guid id, string typeId, bool enabled, JsonElement options)
    {
        if (!_types.TryGetValue(typeId, out var type))
        {
            Trace.WriteLine($"Keeping saved step '{typeId}', whose processor type is not available.");
            return new PipelineStep(id, typeId, enabled, options);
        }

        var instance = type.CreateInstance();
        if (options.ValueKind != JsonValueKind.Undefined && !instance.Processor.TryApplySettingsJson(options.GetRawText()))
        {
            Trace.WriteLine($"Ignoring invalid saved settings for '{typeId}'.");
        }

        return new PipelineStep(id, type, instance, enabled);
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
            if (step.Instance is { } instance)
            {
                instance.Processor.SettingsChanged += OnStepSettingsChanged;
            }
        }
    }

    private void Unsubscribe(IEnumerable<PipelineStep> steps)
    {
        foreach (var step in steps)
        {
            step.EnabledChanged -= OnStepEnabledChanged;
            if (step.Instance is { } instance)
            {
                instance.Processor.SettingsChanged -= OnStepSettingsChanged;
            }
        }
    }

    private void OnStepEnabledChanged(object? sender, EventArgs e)
    {
        OutputChanged?.Invoke(this, EventArgs.Empty);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void OnStepSettingsChanged(object? sender, EventArgs e)
    {
        if (Array.Find(_steps, s => ReferenceEquals(s.Instance?.Processor, sender)) is { IsEnabled: true })
        {
            OutputChanged?.Invoke(this, EventArgs.Empty);
        }

        Changed?.Invoke(this, EventArgs.Empty);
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
