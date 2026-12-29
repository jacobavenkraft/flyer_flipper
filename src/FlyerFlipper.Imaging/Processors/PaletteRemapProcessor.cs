using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>Gives the image's theme colours new ones, keeping the shading (see <see cref="PaletteMap"/>).</summary>
/// <remarks>
/// The buffers are <b>premultiplied</b>: a pixel's own colour is looked up without its alpha, and the change is
/// scaled by the alpha. Alpha itself never changes.
/// </remarks>
public sealed class PaletteRemapProcessor : IConfigurableImageProcessor, IOriginalImageProcessor, IDisposable
{
    private readonly ProcessorSettings<PaletteRemapOptions> _settings;
    private readonly IPaletteDetector _detector;
    private readonly Lock _mapLock = new();
    private PaletteRemapOptions _lastSeen;
    private PaletteRemapOptions? _mapOptions;
    private PaletteMap? _map;

    public PaletteRemapProcessor(ProcessorSettings<PaletteRemapOptions> settings, IPaletteDetector detector)
    {
        _settings = settings;
        _detector = detector;
        _lastSeen = settings.Current.WithoutUnusedColors();
        _settings.Changed += OnSettingsChanged;
    }

    public string SettingsId => ProcessorTypeIds.PaletteRemap;

    public event EventHandler? SettingsChanged;

    public bool NeedsOriginal => _settings.Current is { MatchColorsIn: PaletteMatching.OriginalImage, HasEffect: true };

    public string GetSettingsJson() => _settings.ToJson(ProcessorOptionsJsonContext.Default.PaletteRemapOptions);

    public bool TryApplySettingsJson(string json)
        => _settings.TryUpdateFromJson(json, ProcessorOptionsJsonContext.Default.PaletteRemapOptions);

    public ProcessedImage Process(ProcessedImage input, CancellationToken cancellationToken)
    {
        var options = _settings.Current.WithoutUnusedColors();
        if (!options.HasEffect)
        {
            return input;
        }

        var buffer = input.Buffer;
        if (buffer.Format != ImagePixelFormat.Bgra8888Premultiplied)
        {
            throw new NotSupportedException($"Unsupported pixel format {buffer.Format}.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var original = OriginalToMatch(input, options);
        if (options.SourcePalette != PaletteSource.AdjustPerImage)
        {
            return Remap(input, original, GetMap(options), cancellationToken);
        }

        var lookedAt = original ?? buffer;
        var adjusted = AdjustTo(lookedAt, options);
        if (!adjusted.HasEffect)
        {
            return input; // the image already has the new colours
        }

        cancellationToken.ThrowIfCancellationRequested();
        using var map = PaletteMap.CreateFor(lookedAt, adjusted);
        return Remap(input, original, map, cancellationToken);
    }

    /// <summary>The listed colours replaced by the image's own main colours they stand for.</summary>
    private PaletteRemapOptions AdjustTo(ImageBuffer image, PaletteRemapOptions options)
    {
        var detected = _detector.Detect(image);
        var matches = _detector.Match([.. options.Colors.Select(static c => c.Source)], detected);
        return options.WithColors([.. options.Colors.Select((c, i) => matches[i] < 0 ? c : new PaletteEntry(detected[matches[i]], c.Target, c.Keep))]);
    }

    private static ProcessedImage Remap(ProcessedImage input, ImageBuffer? original, PaletteMap map, CancellationToken cancellationToken)
    {
        var buffer = input.Buffer;
        var source = buffer.Pixels.Span;
        var memory = PixelMemory.Allocate(source.Length);
        var pixels = memory.Span;
        source.CopyTo(pixels);

        if (original is not null)
        {
            RemapByOriginal(original, pixels, buffer, map, cancellationToken);
        }
        else
        {
            RemapInPlace(pixels, buffer, map, cancellationToken);
        }

        return input with { Buffer = new ImageBuffer(memory, buffer.Width, buffer.Height, buffer.Stride, buffer.Format) };
    }

    /// <summary>
    /// The original, when colours are matched there and it isn't what the image already is. An original of another
    /// size can't be compared pixel by pixel; that takes a step whose settings changed while this image was being
    /// processed (it is then made again), or one that moves pixels without saying so. The image so far then has to do.
    /// </summary>
    private static ImageBuffer? OriginalToMatch(ProcessedImage input, PaletteRemapOptions options)
        => options.MatchColorsIn == PaletteMatching.OriginalImage
            && input.Original is { } original
            && !ReferenceEquals(original, input.Buffer)
            && (original.Width, original.Height, original.Format) == (input.Buffer.Width, input.Buffer.Height, input.Buffer.Format)
                ? original
                : null;

    private static void RemapInPlace(Span<byte> pixels, ImageBuffer buffer, PaletteMap map, CancellationToken cancellationToken)
    {
        for (var y = 0; y < buffer.Height; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var row = pixels.Slice(y * buffer.Stride, buffer.Width * 4);
            for (var x = 0; x < row.Length; x += 4)
            {
                var pixel = row.Slice(x, 4);
                var alpha = pixel[3];
                if (alpha == 0)
                {
                    continue;
                }

                var change = map.ChangeOf(
                    PaletteMap.Unscale(pixel[2], alpha), PaletteMap.Unscale(pixel[1], alpha), PaletteMap.Unscale(pixel[0], alpha));
                pixel[0] = Move(pixel[0], change.Z, alpha);
                pixel[1] = Move(pixel[1], change.Y, alpha);
                pixel[2] = Move(pixel[2], change.X, alpha);
            }
        }
    }

    /// <summary>
    /// Takes each pixel back to the original as far as it belongs to what is remapped there, then moves it by what the
    /// original's colour moves by. Where the image still is the original, this is the same as <see cref="RemapInPlace"/>.
    /// </summary>
    private static void RemapByOriginal(
        ImageBuffer original, Span<byte> pixels, ImageBuffer buffer, PaletteMap map, CancellationToken cancellationToken)
    {
        var originals = original.Pixels.Span;
        for (var y = 0; y < buffer.Height; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var row = pixels.Slice(y * buffer.Stride, buffer.Width * 4);
            var originalRow = originals.Slice(y * original.Stride, buffer.Width * 4);
            for (var x = 0; x < row.Length; x += 4)
            {
                var pixel = row.Slice(x, 4);
                var from = originalRow.Slice(x, 4);
                var (alpha, fromAlpha) = (pixel[3], from[3]);
                if (alpha == 0 || fromAlpha == 0)
                {
                    continue;
                }

                var (red, green, blue) = (
                    PaletteMap.Unscale(from[2], fromAlpha), PaletteMap.Unscale(from[1], fromAlpha), PaletteMap.Unscale(from[0], fromAlpha));
                var change = map.ChangeOf(red, green, blue);
                pixel[0] = MoveFrom(pixel[0], blue, change.Z, change.W, alpha);
                pixel[1] = MoveFrom(pixel[1], green, change.Y, change.W, alpha);
                pixel[2] = MoveFrom(pixel[2], red, change.X, change.W, alpha);
            }
        }
    }

    private static byte Move(byte value, float change, byte alpha)
        => (byte)Math.Clamp(value + (change * alpha / 255f) + 0.5f, 0, alpha);

    private static byte MoveFrom(byte value, byte original, float change, float belongs, byte alpha)
    {
        var scale = alpha / 255f;
        return (byte)Math.Clamp(value + (belongs * ((original * scale) - value)) + (change * scale) + 0.5f, 0, alpha);
    }

    /// <summary>The map for these options, made once and shared by every image rendered with them.</summary>
    private PaletteMap GetMap(PaletteRemapOptions options)
    {
        lock (_mapLock)
        {
            if (_map is null || !options.Equals(_mapOptions))
            {
                _map = PaletteMap.Create(options);
                _mapOptions = options;
            }

            return _map;
        }
    }

    private void OnSettingsChanged(object? sender, PaletteRemapOptions e)
    {
        // The new colour of a kept row isn't used, and while no colour is remapped nothing else matters either.
        var used = e.WithoutUnusedColors();
        var affectsOutput = (_lastSeen.HasEffect || used.HasEffect) && !used.Equals(_lastSeen);
        _lastSeen = used;
        if (affectsOutput)
        {
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Dispose() => _settings.Changed -= OnSettingsChanged;
}
