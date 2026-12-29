namespace FlyerFlipper.Imaging.Processors;

/// <summary>What decides whether two colours are "the same": a hue, or for black, greys and white, how bright they are.</summary>
internal readonly record struct ColorKind
{
    /// <summary>Colours less colourful than this count as black, grey or white. As in <see cref="PaletteMap"/>.</summary>
    private const double NeutralChroma = 0.05;

    /// <summary>How far apart two hues can be: red matches deep and light reds, not orange.</summary>
    private const double MostHueDifference = 20 * Math.PI / 180;

    /// <summary>How far apart the brightness of two blacks, greys or whites can be.</summary>
    private const double MostBrightnessDifference = 0.25;

    private readonly bool _isNeutral;
    private readonly double _value;

    public ColorKind(OkLab color)
    {
        _isNeutral = color.Chroma < NeutralChroma;
        _value = _isNeutral ? color.L : Math.Atan2(color.B, color.A);
    }

    public bool CanStandFor(ColorKind other)
    {
        if (_isNeutral != other._isNeutral)
        {
            return false;
        }

        var apart = Math.Abs(_value - other._value);
        return _isNeutral ? apart <= MostBrightnessDifference : Math.Min(apart, (2 * Math.PI) - apart) <= MostHueDifference;
    }
}
