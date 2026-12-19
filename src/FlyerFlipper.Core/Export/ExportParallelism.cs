namespace FlyerFlipper.Core.Export;

/// <summary>
/// How many images Export All works on at once (decision 33a). Each one in progress holds a full-size decoded
/// copy, so this also bounds the export's memory. Set only by editing <c>settings.json</c>
/// (<c>"export": { "maxParallelImages": N }</c>); the app always writes the value in effect.
/// </summary>
public static class ExportParallelism
{
    /// <summary>The default never goes above this, however many cores there are.</summary>
    public const int DefaultCeiling = 8;

    /// <summary>A hand-set value is capped here.</summary>
    public const int Max = 64;

    /// <summary>One fewer than the processor count, so the window stays responsive: at least 1, at most <see cref="DefaultCeiling"/>.</summary>
    public static int Default { get; } = Math.Clamp(Environment.ProcessorCount - 1, 1, DefaultCeiling);

    /// <summary>The file's value when usable (above zero, capped at <see cref="Max"/>); otherwise <see cref="Default"/>.</summary>
    public static int From(int? setting) => setting is int count and > 0 ? Math.Min(count, Max) : Default;
}
