using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>
/// Shifts random strips of the image along their length, wrapping around, with red and blue pulled apart from
/// green.
/// </summary>
/// <remarks>
/// The buffers are <b>premultiplied</b>, and the three colours of an output pixel can come from source pixels
/// of different alpha. The output takes the largest of the three alphas: every colour is then still within its
/// alpha, and the coloured fringes show beside a transparent area instead of vanishing.
/// </remarks>
public sealed class GlitchBandsProcessor : IConfigurableImageProcessor, IDisposable
{
    private readonly ProcessorSettings<GlitchBandsOptions> _settings;
    private GlitchBandsOptions _lastSeen;

    public GlitchBandsProcessor(ProcessorSettings<GlitchBandsOptions> settings)
    {
        _settings = settings;
        _lastSeen = settings.Current;
        _settings.Changed += OnSettingsChanged;
    }

    public string SettingsId => ProcessorTypeIds.GlitchBands;

    public event EventHandler? SettingsChanged;

    public string GetSettingsJson() => _settings.ToJson(ProcessorOptionsJsonContext.Default.GlitchBandsOptions);

    public bool TryApplySettingsJson(string json)
        => _settings.TryUpdateFromJson(json, ProcessorOptionsJsonContext.Default.GlitchBandsOptions);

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

        var isHorizontal = options.Orientation == BandOrientation.Horizontal;
        var bands = isHorizontal
            ? PickBands(options, SeededNoise.For(options.Seed, input), across: buffer.Height, along: buffer.Width)
            : PickBands(options, SeededNoise.For(options.Seed, input), across: buffer.Width, along: buffer.Height);

        var source = buffer.Pixels.Span;
        var memory = PixelMemory.Allocate(source.Length);
        var pixels = memory.Span;
        source.CopyTo(pixels);

        if (isHorizontal)
        {
            ShiftSideways(source, pixels, buffer, bands, cancellationToken);
        }
        else
        {
            ShiftUpAndDown(source, pixels, buffer, bands, cancellationToken);
        }

        return input with { Buffer = new ImageBuffer(memory, buffer.Width, buffer.Height, buffer.Stride, buffer.Format) };
    }

    /// <summary>
    /// A glitched strip: rows (or columns) from <paramref name="Start"/> up to <paramref name="End"/>, and how
    /// many pixels each colour moves along it, from 0 up to the image's length.
    /// </summary>
    private readonly record struct Band(int Start, int End, int Blue, int Green, int Red);

    /// <summary>
    /// Cuts the image into bands and picks the glitched ones. Everything is worked out as a share of the image,
    /// so a thumbnail gets the same bands as the full picture (until they are thinner than its pixels).
    /// </summary>
    private static List<Band> PickBands(GlitchBandsOptions options, SeededNoise noise, int across, int along)
    {
        var bands = new List<Band>();
        var size = across * (options.BandSizePercent / 100.0);
        var split = ToPixels(options.ColorSplitPercent / 100.0, along);

        var edge = 0.0;
        var start = 0;
        for (var index = 0; start < across; index++)
        {
            var bits = noise.Bits(index, 0);
            edge += Math.Max(1.0, size * (1.0 + (0.75 * SeededNoise.ToSigned(bits))));
            var end = (int)Math.Min(across, Math.Floor(edge + 0.5));

            var chance = ((bits >> 16) & 0xFFFF) / 65536.0;
            if (chance < options.CoveragePercent / 100.0)
            {
                var shift = ToPixels(SeededNoise.ToSigned(bits >> 32) * (options.ShiftPercent / 100.0), along);
                bands.Add(new Band(start, end, Wrap(shift - split, along), Wrap(shift, along), Wrap(shift + split, along)));
            }

            start = end;
        }

        return bands;
    }

    /// <summary>Whole turns are dropped first, so that no percentage is too large to convert.</summary>
    private static int ToPixels(double share, int length) => (int)Math.Round(share % 1.0 * length);

    private static int Wrap(int value, int length) => ((value % length) + length) % length;

    private static void ShiftSideways(
        ReadOnlySpan<byte> source, Span<byte> pixels, ImageBuffer buffer, List<Band> bands, CancellationToken cancellationToken)
    {
        var rowBytes = buffer.Width * 4;
        foreach (var band in bands)
        {
            // Where the first pixel's colours come from.
            var firstBlue = Wrap(-band.Blue, buffer.Width) * 4;
            var firstGreen = Wrap(-band.Green, buffer.Width) * 4;
            var firstRed = Wrap(-band.Red, buffer.Width) * 4;

            for (var y = band.Start; y < band.End; y++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var from = source.Slice(y * buffer.Stride, rowBytes);
                var to = pixels.Slice(y * buffer.Stride, rowBytes);

                int blue = firstBlue, green = firstGreen, red = firstRed;
                for (var x = 0; x < rowBytes; x += 4)
                {
                    to[x] = from[blue];
                    to[x + 1] = from[green + 1];
                    to[x + 2] = from[red + 2];
                    to[x + 3] = Math.Max(from[green + 3], Math.Max(from[blue + 3], from[red + 3]));

                    blue = blue + 4 == rowBytes ? 0 : blue + 4;
                    green = green + 4 == rowBytes ? 0 : green + 4;
                    red = red + 4 == rowBytes ? 0 : red + 4;
                }
            }
        }
    }

    private static void ShiftUpAndDown(
        ReadOnlySpan<byte> source, Span<byte> pixels, ImageBuffer buffer, List<Band> bands, CancellationToken cancellationToken)
    {
        // Row by row rather than band by band, so memory is read and written in order.
        for (var y = 0; y < buffer.Height; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var band in bands)
            {
                var bytes = (band.End - band.Start) * 4;
                var blue = Row(source, y - band.Blue);
                var green = Row(source, y - band.Green);
                var red = Row(source, y - band.Red);
                var to = pixels.Slice((y * buffer.Stride) + (band.Start * 4), bytes);

                for (var x = 0; x < to.Length; x += 4)
                {
                    to[x] = blue[x];
                    to[x + 1] = green[x + 1];
                    to[x + 2] = red[x + 2];
                    to[x + 3] = Math.Max(green[x + 3], Math.Max(blue[x + 3], red[x + 3]));
                }

                ReadOnlySpan<byte> Row(ReadOnlySpan<byte> all, int row)
                    => all.Slice((Wrap(row, buffer.Height) * buffer.Stride) + (band.Start * 4), bytes);
            }
        }
    }

    private void OnSettingsChanged(object? sender, GlitchBandsOptions e)
    {
        // Changing, say, the seed while nothing is glitched changes no output.
        var affectsOutput = _lastSeen.HasEffect || e.HasEffect;
        _lastSeen = e;
        if (affectsOutput)
        {
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose() => _settings.Changed -= OnSettingsChanged;
}
