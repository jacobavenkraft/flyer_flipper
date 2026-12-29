using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using SkiaSharp;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>
/// Resizes images the way <see cref="ResizeOptions.Mode"/> says (decision 37). An image that is already the right
/// size passes through unchanged.
/// </summary>
public sealed class ResizeProcessor : IConfigurableImageProcessor, IPixelMovingProcessor, IDisposable
{
    private readonly ProcessorSettings<ResizeOptions> _settings;

    public ResizeProcessor(ProcessorSettings<ResizeOptions> settings)
    {
        _settings = settings;
        _settings.Changed += OnSettingsChanged;
    }

    public string SettingsId => ProcessorTypeIds.Resize;

    public event EventHandler? SettingsChanged;

    public string GetSettingsJson() => _settings.ToJson(ProcessorOptionsJsonContext.Default.ResizeOptions);

    public bool TryApplySettingsJson(string json)
        => _settings.TryUpdateFromJson(json, ProcessorOptionsJsonContext.Default.ResizeOptions);

    public ProcessedImage Process(ProcessedImage input, CancellationToken cancellationToken)
    {
        var buffer = input.Buffer;
        var plan = ResizePlan.For(_settings.Current, buffer.Width, buffer.Height, input.PreviewEdge);
        if (plan.Keeps(buffer.Width, buffer.Height))
        {
            return input;
        }

        cancellationToken.ThrowIfCancellationRequested();
        using var source = SkiaImageBuffers.WrapPinned(buffer, out var pin);
        using (pin)
        {
            // The used part shares the source's pixels, so cropping copies nothing.
            using var used = new SKBitmap();
            if (!source.ExtractSubset(used, SKRectI.Create(plan.CropX, plan.CropY, plan.CropWidth, plan.CropHeight)))
            {
                throw new InvalidOperationException($"SkiaSharp failed to crop {buffer.Width}x{buffer.Height} to {plan.CropWidth}x{plan.CropHeight}.");
            }

            using var resized = used.Resize(SkiaImageBuffers.CreateInfo(plan.Width, plan.Height), SKFilterQuality.High)
                ?? throw new InvalidOperationException($"SkiaSharp failed to resize {plan.CropWidth}x{plan.CropHeight} to {plan.Width}x{plan.Height}.");
            return input with { Buffer = SkiaImageBuffers.ToImageBuffer(resized) };
        }
    }

    private void OnSettingsChanged(object? sender, ResizeOptions e) => SettingsChanged?.Invoke(this, EventArgs.Empty);

    public void Dispose() => _settings.Changed -= OnSettingsChanged;
}
