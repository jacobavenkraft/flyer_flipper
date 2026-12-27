using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>Adds random variation to every pixel, from light film grain up to full static.</summary>
/// <remarks>
/// The buffers are <b>premultiplied</b>, so the variation is scaled by each pixel's alpha and the result kept
/// between 0 and that alpha. Transparent pixels therefore stay empty, and alpha itself never changes.
/// </remarks>
public sealed class GrainProcessor : IConfigurableImageProcessor, IDisposable
{
    private readonly ProcessorSettings<GrainOptions> _settings;
    private GrainOptions _lastSeen;

    public GrainProcessor(ProcessorSettings<GrainOptions> settings)
    {
        _settings = settings;
        _lastSeen = settings.Current;
        _settings.Changed += OnSettingsChanged;
    }

    public string SettingsId => ProcessorTypeIds.Grain;

    public event EventHandler? SettingsChanged;

    public string GetSettingsJson() => _settings.ToJson(ProcessorOptionsJsonContext.Default.GrainOptions);

    public bool TryApplySettingsJson(string json)
        => _settings.TryUpdateFromJson(json, ProcessorOptionsJsonContext.Default.GrainOptions);

    public ProcessedImage Process(ProcessedImage input, CancellationToken cancellationToken)
    {
        var options = _settings.Current;
        if (!options.HasEffect)
        {
            return input;
        }

        var buffer = input.Buffer;
        if (buffer.Format != ImagePixelFormat.Bgra8888Premultiplied)
        {
            throw new NotSupportedException($"Unsupported pixel format {buffer.Format}.");
        }

        var noise = SeededNoise.For(options.Seed, input);
        var amount = options.AmountPercent / 100.0;
        var grain = Math.Max(1.0, Math.Min(buffer.Width, buffer.Height) * (options.SizePercent / 100.0));

        var source = buffer.Pixels.Span;
        var memory = PixelMemory.Allocate(source.Length);
        var pixels = memory.Span;
        source.CopyTo(pixels);

        for (var y = 0; y < buffer.Height; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var row = pixels.Slice(y * buffer.Stride, buffer.Width * 4);
            var grainY = (int)(y / grain);

            var grainX = -1;
            double blue = 0, green = 0, red = 0;
            for (var x = 0; x < buffer.Width; x++)
            {
                var column = (int)(x / grain);
                if (column != grainX)
                {
                    grainX = column;
                    var bits = noise.Bits(grainX, grainY);
                    blue = SeededNoise.ToSigned(bits) * amount;
                    green = options.IsColored ? SeededNoise.ToSigned(bits >> 16) * amount : blue;
                    red = options.IsColored ? SeededNoise.ToSigned(bits >> 32) * amount : blue;
                }

                var pixel = row.Slice(x * 4, 4);
                var alpha = pixel[3];
                pixel[0] = Shift(pixel[0], blue, alpha);
                pixel[1] = Shift(pixel[1], green, alpha);
                pixel[2] = Shift(pixel[2], red, alpha);
            }
        }

        return input with { Buffer = new ImageBuffer(memory, buffer.Width, buffer.Height, buffer.Stride, buffer.Format) };
    }

    private static byte Shift(byte value, double shift, byte alpha)
        => (byte)Math.Clamp(Math.Round(value + (shift * alpha)), 0, alpha);

    private void OnSettingsChanged(object? sender, GrainOptions e)
    {
        // Changing the size or the seed while the amount is zero changes no output.
        var affectsOutput = _lastSeen.HasEffect || e.HasEffect;
        _lastSeen = e;
        if (affectsOutput)
        {
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose() => _settings.Changed -= OnSettingsChanged;
}
