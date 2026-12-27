using System.Text.Json.Serialization;

namespace FlyerFlipper.Core.Settings;

/// <summary>
/// The controls panel's dragged size for each layout (Slice 21), in device-independent pixels along the split:
/// its height in the vertical layout, its width in the horizontal one. A missing value means the panel's minimum.
/// </summary>
public sealed record ControlsPanelSettings
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Vertical { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Horizontal { get; init; }
}
