namespace FlyerFlipper.Core.Pipeline;

public sealed class ImageProcessingPipeline : IImageProcessingPipeline, IDisposable
{
    private readonly PipelineSteps? _steps;
    private readonly IImageProcessor[] _fixed;
    private IImageProcessor[] _processors;

    /// <summary>A pipeline of fixed processors, run in <see cref="IImageProcessor.Order"/> sequence.</summary>
    public ImageProcessingPipeline(IEnumerable<IImageProcessor> processors)
    {
        ArgumentNullException.ThrowIfNull(processors);

        // OrderBy is stable, so equal Order values keep DI registration order.
        _fixed = processors.OrderBy(static p => p.Order).ToArray();
        _processors = _fixed;

        foreach (var configurable in _fixed.OfType<IConfigurableImageProcessor>())
        {
            configurable.SettingsChanged += OnProcessorSettingsChanged;
        }
    }

    /// <summary>
    /// The user's pipeline (decision 32a): the available steps in list order, then any fixed stages (such
    /// as the debug-only diagnostic logger) in <see cref="IImageProcessor.Order"/> sequence.
    /// </summary>
    public ImageProcessingPipeline(PipelineSteps steps, IEnumerable<IImageProcessor> fixedStages)
        : this(fixedStages)
    {
        ArgumentNullException.ThrowIfNull(steps);
        _steps = steps;
        _processors = Snapshot();
        _steps.StepsChanged += OnStepsChanged;
        _steps.Changed += OnProcessorSettingsChanged;
    }

    /// <summary>The processors in execution order, as of now.</summary>
    public IReadOnlyList<IImageProcessor> Processors => Volatile.Read(ref _processors);

    public event EventHandler? SettingsChanged;

    public ProcessedImage Process(ProcessedImage input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        // One snapshot for the whole image, so a list change part way through cannot mix two pipelines
        // (decision 32b).
        var processors = Volatile.Read(ref _processors);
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
        => [.. _steps!.Steps.Where(static s => s.IsAvailable).Select(static s => (IImageProcessor)s.Instance!.Processor), .. _fixed];

    // The steps raise Changed straight after, which tells listeners the output changed.
    private void OnStepsChanged(object? sender, EventArgs e) => Volatile.Write(ref _processors, Snapshot());

    private void OnProcessorSettingsChanged(object? sender, EventArgs e) => SettingsChanged?.Invoke(this, EventArgs.Empty);

    public void Dispose()
    {
        foreach (var configurable in _fixed.OfType<IConfigurableImageProcessor>())
        {
            configurable.SettingsChanged -= OnProcessorSettingsChanged;
        }

        if (_steps is not null)
        {
            _steps.StepsChanged -= OnStepsChanged;
            _steps.Changed -= OnProcessorSettingsChanged;
        }
    }
}
