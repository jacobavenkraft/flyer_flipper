using System.Text.Json;

namespace FlyerFlipper.Core.Pipeline;

/// <summary>
/// One step of the pipeline (decision 32a): an id, a processor type, and its own processor and settings.
/// </summary>
/// <remarks>
/// A saved step whose type is not registered (say, a plugin that is no longer installed) is kept as an
/// <em>unavailable</em> step: it does nothing and shows no settings, but its options are written back
/// unchanged, so they come back if the type does.
/// </remarks>
public sealed class PipelineStep : IDisposable
{
    private readonly JsonElement _unavailableOptions;

    internal PipelineStep(Guid id, IProcessorType type, ProcessorInstance instance)
    {
        Id = id;
        TypeId = type.TypeId;
        Type = type;
        Instance = instance;
    }

    internal PipelineStep(Guid id, string typeId, JsonElement options)
    {
        Id = id;
        TypeId = typeId;
        _unavailableOptions = options.ValueKind == JsonValueKind.Undefined ? default : options.Clone();
    }

    public Guid Id { get; }

    public string TypeId { get; }

    /// <summary>Null for an unavailable step.</summary>
    public IProcessorType? Type { get; }

    /// <summary>The step's processor and settings; null for an unavailable step.</summary>
    public ProcessorInstance? Instance { get; }

    public bool IsAvailable => Instance is not null;

    public string DisplayName => Type?.DisplayName ?? TypeId;

    /// <summary>The step's options as JSON: the processor's own, or what was saved for an unavailable step.</summary>
    public JsonElement CaptureOptions()
    {
        if (Instance is null)
        {
            return _unavailableOptions;
        }

        using var document = JsonDocument.Parse(Instance.Processor.GetSettingsJson());
        return document.RootElement.Clone();
    }

    public void Dispose() => Instance?.Dispose();
}
