namespace FlyerFlipper.Core.Pipeline;

public sealed class ImageProcessingPipeline : IImageProcessingPipeline, IDisposable
{
    private readonly PipelineSteps? _steps;

    /// <summary>
    /// Stages that are not the user's steps and always run, after them, in <see cref="IImageProcessor.Order"/>
    /// sequence (such as the debug-only diagnostic logger). A pipeline made without steps is only these.
    /// </summary>
    private readonly IImageProcessor[] _fixedStages;

    /// <summary>What runs now: the steps that are on, then the fixed stages. Swapped whole, never changed.</summary>
    private IImageProcessor[] _processors;

    /// <summary>A pipeline of fixed stages only, run in <see cref="IImageProcessor.Order"/> sequence.</summary>
    public ImageProcessingPipeline(IEnumerable<IImageProcessor> fixedStages)
    {
        ArgumentNullException.ThrowIfNull(fixedStages);

        // OrderBy is stable, so equal Order values keep DI registration order.
        _fixedStages = fixedStages.OrderBy(static p => p.Order).ToArray();
        _processors = _fixedStages;

        foreach (var configurable in _fixedStages.OfType<IConfigurableImageProcessor>())
        {
            configurable.SettingsChanged += OnFixedStageSettingsChanged;
        }
    }

    /// <summary>
    /// The user's pipeline (decision 32a): the steps that are on, in list order, then the fixed stages.
    /// </summary>
    public ImageProcessingPipeline(PipelineSteps steps, IEnumerable<IImageProcessor> fixedStages)
        : this(fixedStages)
    {
        ArgumentNullException.ThrowIfNull(steps);
        _steps = steps;
        _processors = Snapshot();
        _steps.OutputChanged += OnStepsOutputChanged;
    }

    /// <summary>The processors in execution order, as of now.</summary>
    public IReadOnlyList<IImageProcessor> Processors => CurrentProcessors;

    public event EventHandler? SettingsChanged;

    /// <summary>
    /// The current snapshot, as an array so <see cref="Process"/> loops over it without allocating an
    /// enumerator for every image.
    /// </summary>
    private IImageProcessor[] CurrentProcessors => Volatile.Read(ref _processors);

    public ProcessedImage Process(ProcessedImage input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        // One snapshot for the whole image, so a list change part way through cannot mix two pipelines
        // (decision 32b). Read once into a local; never index the field inside the loop.
        var processors = CurrentProcessors;
        var current = input;
        foreach (var processor in processors)
        {
            cancellationToken.ThrowIfCancellationRequested();
            current = processor.Process(current, cancellationToken)
                ?? throw new InvalidOperationException($"{processor.GetType().Name} returned no image.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        return current;
    }

    private IImageProcessor[] Snapshot()
        => [.. _steps!.Steps.Where(static s => s.Runs).Select(static s => (IImageProcessor)s.Instance!.Processor), .. _fixedStages];

    // Rebuilt on every output change, not only list changes, so turning a step on or off is picked up; the
    // array is a handful of references. The new snapshot is in place before listeners hear about it.
    private void OnStepsOutputChanged(object? sender, EventArgs e)
    {
        Volatile.Write(ref _processors, Snapshot());
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnFixedStageSettingsChanged(object? sender, EventArgs e) => SettingsChanged?.Invoke(this, EventArgs.Empty);

    public void Dispose()
    {
        foreach (var configurable in _fixedStages.OfType<IConfigurableImageProcessor>())
        {
            configurable.SettingsChanged -= OnFixedStageSettingsChanged;
        }

        if (_steps is not null)
        {
            _steps.OutputChanged -= OnStepsOutputChanged;
        }
    }
}
