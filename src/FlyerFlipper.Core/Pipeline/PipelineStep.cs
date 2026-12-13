using System.Text.Json;

namespace FlyerFlipper.Core.Pipeline;

/// <summary>
/// One step of the pipeline (decision 32a): an id, a processor type, whether it is on, an optional name, and its
/// own processor and settings.
/// </summary>
/// <remarks>
/// A saved step whose type is not registered (say, a plugin that is no longer installed) is kept as an
/// <em>unavailable</em> step: it does nothing and shows no settings, but its on/off and options are written
/// back unchanged, so they come back if the type does.
/// </remarks>
public sealed class PipelineStep : IDisposable
{
    private readonly JsonElement _unavailableOptions;
    private bool _isEnabled;
    private string? _label;

    internal PipelineStep(Guid id, IProcessorType type, ProcessorInstance instance, bool isEnabled, string? label = null)
    {
        Id = id;
        TypeId = type.TypeId;
        Type = type;
        Instance = instance;
        _isEnabled = isEnabled;
        _label = OwnLabel(label);
    }

    internal PipelineStep(Guid id, string typeId, bool isEnabled, JsonElement options, string? label = null)
    {
        Id = id;
        TypeId = typeId;
        _isEnabled = isEnabled;
        _unavailableOptions = options.ValueKind == JsonValueKind.Undefined ? default : options.Clone();
        _label = OwnLabel(label);
    }

    public Guid Id { get; }

    public string TypeId { get; }

    /// <summary>Null for an unavailable step.</summary>
    public IProcessorType? Type { get; }

    /// <summary>The step's processor and settings; null for an unavailable step.</summary>
    public ProcessorInstance? Instance { get; }

    public bool IsAvailable => Instance is not null;

    /// <summary>The type's own name; for an unavailable step, its type id.</summary>
    public string TypeName => Type?.DisplayName ?? TypeId;

    /// <summary>The name shown for the step: its <see cref="Label"/>, or else its type's name.</summary>
    public string DisplayName => _label ?? TypeName;

    /// <summary>
    /// The step's own name (decision 32f), or null to go by its type's name. Blank, or the type's name itself,
    /// becomes null. Set on the UI thread.
    /// </summary>
    public string? Label
    {
        get => _label;
        set
        {
            var label = OwnLabel(value);
            if (string.Equals(_label, label, StringComparison.Ordinal))
            {
                return;
            }

            _label = label;
            LabelChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Raised after <see cref="Label"/> (and so <see cref="DisplayName"/>) changes.</summary>
    public event EventHandler? LabelChanged;

    /// <summary>
    /// Whether the step runs (decision 32c). An off step stays in the list with its settings; the pipeline
    /// skips it. Set on the UI thread.
    /// </summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (_isEnabled == value)
            {
                return;
            }

            _isEnabled = value;
            EnabledChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Raised after <see cref="IsEnabled"/> changes.</summary>
    public event EventHandler? EnabledChanged;

    /// <summary>True when the pipeline runs this step.</summary>
    public bool Runs => _isEnabled && Instance is not null;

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

    /// <summary>The label trimmed; null when blank or just the type's name.</summary>
    private string? OwnLabel(string? label)
    {
        var trimmed = label?.Trim();
        return string.IsNullOrEmpty(trimmed) || string.Equals(trimmed, TypeName, StringComparison.Ordinal) ? null : trimmed;
    }

    public void Dispose() => Instance?.Dispose();
}
