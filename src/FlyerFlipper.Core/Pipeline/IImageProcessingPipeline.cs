namespace FlyerFlipper.Core.Pipeline;

public interface IImageProcessingPipeline
{
    /// <summary>
    /// Raised (on the UI thread) when any processor's settings or the list of steps change, meaning images
    /// processed earlier no longer match what <see cref="Process"/> would now produce.
    /// </summary>
    event EventHandler? SettingsChanged;

    /// <summary>
    /// Runs every processor in pipeline order, feeding each the previous output. With no processors the
    /// input is returned unchanged. Thread-safe: each call uses the steps as they were when it started.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled between steps.</exception>
    ProcessedImage Process(ProcessedImage input, CancellationToken cancellationToken = default);
}
