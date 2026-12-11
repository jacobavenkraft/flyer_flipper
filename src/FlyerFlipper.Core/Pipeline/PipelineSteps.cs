using System.Diagnostics;
using System.Text.Json;
using FlyerFlipper.Core.Settings;

namespace FlyerFlipper.Core.Pipeline;

/// <summary>
/// The user's pipeline: an ordered list of steps (decision 32a). It starts as the default pipeline, one
/// step per registered type in <see cref="IProcessorType.DefaultOrder"/>, and is replaced from settings at
/// startup. Lives on the UI thread; the pipeline takes a snapshot of it to process with.
/// </summary>
public sealed class PipelineSteps : IDisposable
{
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

        _steps = [.. Types.Select(static t => new PipelineStep(Guid.NewGuid(), t, t.CreateInstance()))];
        Subscribe(_steps);
    }

    /// <summary>The registered processor types, in default order.</summary>
    public IReadOnlyList<IProcessorType> Types { get; }

    /// <summary>The steps, in processing order. Replaced as a whole, never changed in place.</summary>
    public IReadOnlyList<PipelineStep> Steps => _steps;

    /// <summary>Raised when the list of steps changes.</summary>
    public event EventHandler? StepsChanged;

    /// <summary>
    /// Raised when anything changes what the pipeline produces or what would be saved: the list of steps,
    /// or a step's settings.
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
            steps.Add(CreateStep(id, entry.Type, entry.Options));
        }

        Replace([.. steps]);
    }

    /// <summary>
    /// Replaces the steps from a settings file written before version 2, where each processor had one set
    /// of settings keyed by its type id: one step per registered type in default order, then entries for
    /// types no longer registered, kept as unavailable steps.
    /// </summary>
    public void LoadLegacy(IReadOnlyDictionary<string, JsonElement>? processors)
    {
        processors ??= new Dictionary<string, JsonElement>();
        var ids = new HashSet<Guid>();
        var steps = new List<PipelineStep>();
        foreach (var type in Types)
        {
            steps.Add(CreateStep(NewId(ids), type.TypeId, processors.TryGetValue(type.TypeId, out var options) ? options : default));
        }

        foreach (var (typeId, options) in processors.Where(p => !_types.ContainsKey(p.Key)).OrderBy(static p => p.Key, StringComparer.Ordinal))
        {
            steps.Add(new PipelineStep(NewId(ids), typeId, options));
        }

        Replace([.. steps]);
    }

    /// <summary>The steps as they would be saved.</summary>
    public IReadOnlyList<PipelineStepSettings> Capture()
        => [.. _steps.Select(static s => new PipelineStepSettings(s.Id, s.TypeId, s.CaptureOptions()))];

    private PipelineStep CreateStep(Guid id, string typeId, JsonElement options)
    {
        if (!_types.TryGetValue(typeId, out var type))
        {
            Trace.WriteLine($"Keeping saved step '{typeId}', whose processor type is not available.");
            return new PipelineStep(id, typeId, options);
        }

        var instance = type.CreateInstance();
        if (options.ValueKind != JsonValueKind.Undefined && !instance.Processor.TryApplySettingsJson(options.GetRawText()))
        {
            Trace.WriteLine($"Ignoring invalid saved settings for '{typeId}'.");
        }

        return new PipelineStep(id, type, instance);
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
            if (step.Instance is { } instance)
            {
                instance.Processor.SettingsChanged -= OnStepSettingsChanged;
            }
        }
    }

    private void OnStepSettingsChanged(object? sender, EventArgs e) => Changed?.Invoke(this, EventArgs.Empty);

    public void Dispose()
    {
        Unsubscribe(_steps);
        foreach (var step in _steps)
        {
            step.Dispose();
        }
    }
}
