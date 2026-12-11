using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>
/// Twists a circular region of the image around a point, as if it were being drawn down a drain.
/// </summary>
/// <remarks>
/// Worked <em>backwards</em>, as image warps must be: for each destination pixel, rotate its offset from
/// the centre by the twist angle for that radius and read the source there. Pushing pixels forwards
/// instead would leave gaps wherever the spiral stretches them apart.
/// <para>
/// The angle depends only on the distance from the centre, falling linearly from the full twist at the
/// centre to nothing at the radius — so no <c>Atan2</c> is needed, only a square root and one
/// sine/cosine per pixel, and there is no hard edge where the effect stops.
/// </para>
/// <para>
/// Source pixels are sampled bilinearly, which is exactly correct here: the buffers are
/// <b>premultiplied</b>, and linear interpolation of premultiplied colour is the form that does not
/// bleed colour out of transparent pixels.
/// </para>
/// </remarks>
public sealed class WarpProcessor : IConfigurableImageProcessor, IDisposable
{
    private readonly ProcessorSettings<WarpOptions> _settings;
    private WarpOptions _lastSeen;

    public WarpProcessor(ProcessorSettings<WarpOptions> settings)
    {
        _settings = settings;
        _lastSeen = settings.Current;
        _settings.Changed += OnSettingsChanged;
    }

    public int Order => ProcessorOrder.Warp;

    public string SettingsId => ProcessorTypeIds.Warp;

    public event EventHandler? SettingsChanged;

    public string GetSettingsJson() => _settings.ToJson(ProcessorOptionsJsonContext.Default.WarpOptions);

    public bool TryApplySettingsJson(string json)
        => _settings.TryUpdateFromJson(json, ProcessorOptionsJsonContext.Default.WarpOptions);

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

        var width = buffer.Width;
        var height = buffer.Height;

        // Everything is a percentage of a half-extent, so 100% reaches the edge. Working from half
        // extents is what makes the same settings mean the same thing across differently sized images.
        var halfWidth = (width - 1) / 2.0;
        var halfHeight = (height - 1) / 2.0;

        // Anything with a side shorter than two pixels has no circle to speak of, and every sample would
        // land back on the pixel it started from.
        var radius = Math.Min(width, height) / 2.0 * (options.RadiusPercent / 100.0);
        if (radius < 1)
        {
            return input;
        }

        // Screen y grows downwards, so a positive (upward) vertical offset subtracts.
        var centreX = halfWidth + (halfWidth * (options.HorizontalOffsetPercent / 100.0));
        var centreY = halfHeight - (halfHeight * (options.VerticalOffsetPercent / 100.0));
        var twist = options.IntensityDegrees * Math.PI / 180.0;

        var source = buffer.Pixels.Span;
        var memory = PixelMemory.Allocate(source.Length);
        var pixels = memory.Span;
        source.CopyTo(pixels);

        for (var y = 0; y < height; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var row = y * buffer.Stride;
            var dy = y - centreY;

            for (var x = 0; x < width; x++)
            {
                var dx = x - centreX;
                var distance = Math.Sqrt((dx * dx) + (dy * dy));
                if (distance >= radius)
                {
                    continue; // Outside the swirl: the copied original already stands.
                }

                var angle = twist * (1.0 - (distance / radius));
                var (sin, cos) = Math.SinCos(angle);

                // Rotate this pixel's offset backwards to find where its colour comes from.
                var sampleX = centreX + (dx * cos) + (dy * sin);
                var sampleY = centreY - (dx * sin) + (dy * cos);

                SampleBilinear(source, width, height, buffer.Stride, sampleX, sampleY, pixels.Slice(row + (x * 4), 4));
            }
        }

        var warped = new ImageBuffer(memory, width, height, buffer.Stride, buffer.Format);
        return input with { Buffer = warped };
    }

    /// <summary>Reads (<paramref name="sampleX"/>, <paramref name="sampleY"/>), clamped to the image, into <paramref name="destination"/>.</summary>
    private static void SampleBilinear(
        ReadOnlySpan<byte> source, int width, int height, int stride, double sampleX, double sampleY, Span<byte> destination)
    {
        sampleX = Math.Clamp(sampleX, 0, width - 1);
        sampleY = Math.Clamp(sampleY, 0, height - 1);

        var left = (int)Math.Floor(sampleX);
        var top = (int)Math.Floor(sampleY);
        var right = Math.Min(left + 1, width - 1);
        var bottom = Math.Min(top + 1, height - 1);

        var fx = sampleX - left;
        var fy = sampleY - top;

        var topLeft = (top * stride) + (left * 4);
        var topRight = (top * stride) + (right * 4);
        var bottomLeft = (bottom * stride) + (left * 4);
        var bottomRight = (bottom * stride) + (right * 4);

        for (var channel = 0; channel < 4; channel++)
        {
            var upper = (source[topLeft + channel] * (1 - fx)) + (source[topRight + channel] * fx);
            var lower = (source[bottomLeft + channel] * (1 - fx)) + (source[bottomRight + channel] * fx);

            destination[channel] = (byte)Math.Round((upper * (1 - fy)) + (lower * fy), MidpointRounding.AwayFromZero);
        }
    }

    private void OnSettingsChanged(object? sender, WarpOptions e)
    {
        // Moving the centre while the twist is zero, or while warping is off, changes no output.
        var affectsOutput = _lastSeen.HasEffect || e.HasEffect;
        _lastSeen = e;
        if (affectsOutput)
        {
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose() => _settings.Changed -= OnSettingsChanged;
}
