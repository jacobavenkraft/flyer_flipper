namespace FlyerFlipper.Core.Pipeline;

/// <summary>
/// A kind of processor the pipeline can hold steps of (decision 32a): what it is called and how to make
/// one. Each step gets its own processor and settings from <see cref="CreateInstance"/>.
/// </summary>
public interface IProcessorType
{
    /// <summary>Stable id, written to the settings file as the step's type. Equals its processors' <c>SettingsId</c>.</summary>
    string TypeId { get; }

    /// <summary>The name shown to the user.</summary>
    string DisplayName { get; }

    /// <summary>Where the type sits in the default pipeline (see <c>ProcessorOrder</c>).</summary>
    int DefaultOrder { get; }

    /// <summary>A new processor with default options, and the settings it reads.</summary>
    ProcessorInstance CreateInstance();
}

/// <summary>A step's processor and the settings object it shares with that step's settings control.</summary>
public sealed class ProcessorInstance : IDisposable
{
    public ProcessorInstance(IConfigurableImageProcessor processor, IProcessorSettings settings)
    {
        ArgumentNullException.ThrowIfNull(processor);
        ArgumentNullException.ThrowIfNull(settings);
        Processor = processor;
        Settings = settings;
    }

    public IConfigurableImageProcessor Processor { get; }

    /// <summary>The <see cref="ProcessorSettings{TOptions}"/> the processor reads.</summary>
    public IProcessorSettings Settings { get; }

    public void Dispose() => (Processor as IDisposable)?.Dispose();
}

/// <summary>A processor type whose processors read a <see cref="ProcessorSettings{TOptions}"/>.</summary>
public sealed class ProcessorType<TOptions> : IProcessorType
    where TOptions : class
{
    private readonly Func<TOptions> _defaults;
    private readonly Func<ProcessorSettings<TOptions>, IConfigurableImageProcessor> _create;

    public ProcessorType(
        string typeId,
        string displayName,
        int defaultOrder,
        Func<TOptions> defaults,
        Func<ProcessorSettings<TOptions>, IConfigurableImageProcessor> create)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(typeId);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(defaults);
        ArgumentNullException.ThrowIfNull(create);
        TypeId = typeId;
        DisplayName = displayName;
        DefaultOrder = defaultOrder;
        _defaults = defaults;
        _create = create;
    }

    public string TypeId { get; }

    public string DisplayName { get; }

    public int DefaultOrder { get; }

    public ProcessorInstance CreateInstance()
    {
        var settings = new ProcessorSettings<TOptions>(_defaults());
        var processor = _create(settings);
        if (!string.Equals(processor.SettingsId, TypeId, StringComparison.Ordinal))
        {
            (processor as IDisposable)?.Dispose();
            throw new InvalidOperationException($"Type '{TypeId}' made a processor with settings id '{processor.SettingsId}'.");
        }

        return new ProcessorInstance(processor, settings);
    }
}
