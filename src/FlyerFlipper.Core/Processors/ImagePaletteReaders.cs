using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Source;

namespace FlyerFlipper.Core.Processors;

/// <inheritdoc cref="IImagePaletteReaders"/>
public sealed class ImagePaletteReaders(IImageLoader loader, PipelineSteps steps, IPaletteDetector detector) : IImagePaletteReaders
{
    /// <summary>Images are read at a reduced size where their format allows: main colours don't need more.</summary>
    private const int MinimumLongEdge = 512;

    public IImagePaletteReader Open(IProcessorSettings step, PaletteMatching matching)
    {
        ArgumentNullException.ThrowIfNull(step);
        ProcessorInstance[] before = matching == PaletteMatching.ImageSoFar
            ? [.. steps.Steps.TakeWhile(s => !ReferenceEquals(s.Instance?.Settings, step)).Where(static s => s.Runs).Select(Copy)]
            : [];
        return new Reader(loader, detector, before);
    }

    private static ProcessorInstance Copy(PipelineStep step)
    {
        var copy = step.Type!.CreateInstance();
        copy.Processor.TryApplySettingsJson(step.Instance!.Processor.GetSettingsJson());
        return copy;
    }

    private sealed class Reader(IImageLoader loader, IPaletteDetector detector, ProcessorInstance[] before) : IImagePaletteReader
    {
        private readonly IImageProcessor[] _processors = [.. before.Select(static b => b.Processor)];

        public IReadOnlyList<RgbColor> Read(ImageReference image, CancellationToken cancellationToken)
        {
            using var pixels = PixelMemory.BeginScope();
            var source = ProcessedImage.FromSource(loader.LoadAtLeast(image, MinimumLongEdge, cancellationToken), MinimumLongEdge);
            return detector.Detect(ImageProcessingPipeline.Run(_processors, source, cancellationToken).Buffer);
        }

        public void Dispose()
        {
            foreach (var instance in before)
            {
                instance.Dispose();
            }
        }
    }
}
