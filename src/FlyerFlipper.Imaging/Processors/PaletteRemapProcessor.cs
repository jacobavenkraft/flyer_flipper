using FlyerFlipper.Core.Imaging;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.Imaging.Processors;

/// <summary>Gives the image's theme colours new ones, keeping the shading (see <see cref="PaletteMap"/>).</summary>
/// <remarks>
/// The buffers are <b>premultiplied</b>: a pixel's own colour is looked up without its alpha, and the change is
/// scaled by the alpha. Alpha itself never changes.
/// </remarks>
public sealed class PaletteRemapProcessor : IConfigurableImageProcessor, IDisposable
{
    private readonly ProcessorSettings<PaletteRemapOptions> _settings;
    private readonly Lock _mapLock = new();
    private PaletteRemapOptions _lastSeen;
    private PaletteRemapOptions? _mapOptions;
    private PaletteMap? _map;

    public PaletteRemapProcessor(ProcessorSettings<PaletteRemapOptions> settings)
    {
        _settings = settings;
        _lastSeen = settings.Current.WithoutUnusedColors();
        _settings.Changed += OnSettingsChanged;
    }

    public string SettingsId => ProcessorTypeIds.PaletteRemap;

    public event EventHandler? SettingsChanged;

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
        var map = GetMap(options);

        var source = buffer.Pixels.Span;
        var memory = PixelMemory.Allocate(source.Length);
        var pixels = memory.Span;
        source.CopyTo(pixels);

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

                var change = alpha == 255
                    ? map.ChangeOf(pixel[2], pixel[1], pixel[0])
                    : map.ChangeOf(Unscale(pixel[2], alpha), Unscale(pixel[1], alpha), Unscale(pixel[0], alpha));
                pixel[0] = Move(pixel[0], change.Z, alpha);
                pixel[1] = Move(pixel[1], change.Y, alpha);
                pixel[2] = Move(pixel[2], change.X, alpha);
            }
        }

        return input with { Buffer = new ImageBuffer(memory, buffer.Width, buffer.Height, buffer.Stride, buffer.Format) };
    }

    private static byte Unscale(byte value, byte alpha) => (byte)Math.Min(255, ((value * 255) + (alpha / 2)) / alpha);

    private static byte Move(byte value, float change, byte alpha)
        => (byte)Math.Clamp(value + (change * alpha / 255f) + 0.5f, 0, alpha);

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
