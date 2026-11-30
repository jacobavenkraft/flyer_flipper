using System.Text.Json;
using System.Text.Json.Serialization;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Core.Viewport;

namespace FlyerFlipper.Core.Settings;

/// <summary>
/// Everything the app restores on the next launch (PLAN.md decision 16). A plain, serializable snapshot —
/// it knows nothing about individual processors, whose settings are opaque JSON keyed by settings id.
/// </summary>
public sealed record AppSettings
{
    public const int CurrentVersion = 1;

    /// <summary>Schema version, for future migrations.</summary>
    public int Version { get; init; } = CurrentVersion;

    /// <summary>Last successfully loaded image folder.</summary>
    public string? LastFolder { get; init; }

    public LayoutOrientation Orientation { get; init; } = LayoutOrientation.Vertical;

    public ViewportMode ViewportMode { get; init; } = ViewportMode.Grid;

    /// <summary>
    /// Path of the current image relative to <see cref="LastFolder"/> (not its index, so added or removed files
    /// don't shift it; not its file name, which is not unique once subfolders are included — decision 29g).
    /// </summary>
    public string? ViewedImagePath { get; init; }

    /// <summary>The current image's file name, as written before Slice 15. Read as a fallback; no longer written.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ViewedImageFileName { get; init; }

    public ViewportScaleMode ScaleMode { get; init; } = ViewportScaleMode.FitToWindow;

    /// <summary>Header text (not position) of the selected processor tab.</summary>
    public string? ActiveProcessorTab { get; init; }

    public WindowPlacement? Window { get; init; }

    /// <summary>Export folder, format and quality (decision 28g). Null in files written before Slice 14b.</summary>
    public ExportSettings? Export { get; init; }

    /// <summary>Subfolders, formats and names to load (decision 29). Null in files written before Slice 15.</summary>
    public SourceSettings? Source { get; init; }

    /// <summary>Each configurable processor's settings JSON, keyed by its settings id.</summary>
    public IReadOnlyDictionary<string, JsonElement> Processors { get; init; } = new Dictionary<string, JsonElement>();

    /// <summary>
    /// Fills in what a hand-edited or older file left out. The source-generated (AOT) serializer sets an
    /// <c>init</c> property whose key is missing to <c>default(T)</c>, not to its initializer (decision 29h):
    /// a missing <c>processors</c> loads as null, and a missing <c>version</c> as 0. The enums default to their
    /// first member, which is already their default.
    /// </summary>
    public AppSettings Repaired() => this with
    {
        Version = Version <= 0 ? CurrentVersion : Version,
        Processors = Processors ?? new Dictionary<string, JsonElement>(),
    };
}
