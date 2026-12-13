using FlyerFlipper.Core.Settings;

namespace FlyerFlipper.Core.Presets;

/// <summary>A preset file's contents (decision 32i): its steps, as the settings file saves them.</summary>
public sealed record PresetFile
{
    public const int CurrentVersion = 1;

    /// <summary>Schema version, for future migrations.</summary>
    public int Version { get; init; } = CurrentVersion;

    /// <summary>The steps in order. Null only in a damaged file.</summary>
    public IReadOnlyList<PipelineStepSettings>? Steps { get; init; }
}
