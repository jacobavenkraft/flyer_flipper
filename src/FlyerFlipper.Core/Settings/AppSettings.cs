using System.Text.Json;
using System.Text.Json.Serialization;
using FlyerFlipper.Core.Appearance;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Layout;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Core.Viewport;

namespace FlyerFlipper.Core.Settings;

/// <summary>
/// Everything the app restores on the next launch (PLAN.md decision 16). A plain, serializable snapshot —
/// it knows nothing about individual processors: each pipeline step's options are opaque JSON (decision 32).
/// </summary>
public sealed record AppSettings
{
    /// <summary>Version 2 (Slice 18a) saves the pipeline as a list of steps; version 1 had one entry per processor.</summary>
    public const int CurrentVersion = 2;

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

    /// <summary>The theme chosen in View ▸ Theme (Slice 22). Missing in older files, which means <see cref="AppTheme.System"/>.</summary>
    public AppTheme Theme { get; init; } = AppTheme.System;

    /// <summary>The selected step's id (decision 32g).</summary>
    public Guid? ActiveStepId { get; init; }

    /// <summary>Header text of the selected processor tab, as written before version 2. Read as a fallback; no longer written.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ActiveProcessorTab { get; init; }

    public WindowPlacement? Window { get; init; }

    /// <summary>The controls panel's dragged size per layout (Slice 21). Null in older files, or while both are at their minimum.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ControlsPanelSettings? ControlsPanel { get; init; }

    /// <summary>Export folder, format and quality (decision 28g). Null in files written before Slice 14b.</summary>
    public ExportSettings? Export { get; init; }

    /// <summary>Subfolders, formats and names to load (decision 29). Null in files written before Slice 15.</summary>
    public SourceSettings? Source { get; init; }

    /// <summary>The pipeline's steps in order (decision 32). Null in files written before version 2.</summary>
    public IReadOnlyList<PipelineStepSettings>? Pipeline { get; init; }

    /// <summary>The preset last loaded or saved (decision 32i), shown with an edited mark once the steps differ.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Preset { get; init; }

    /// <summary>Thumbnail tuning, changed by hand-editing the file only (<see cref="ThumbnailSettings"/>). Null in older files.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ThumbnailSettings? Thumbnails { get; init; }

    /// <summary>
    /// Each processor's settings JSON keyed by its type id, as written before version 2; read only to build the
    /// pipeline when <see cref="Pipeline"/> is missing. No longer written.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, JsonElement>? Processors { get; init; }

    /// <summary>
    /// Fills in what a hand-edited or older file left out. The source-generated (AOT) serializer sets an
    /// <c>init</c> property whose key is missing to <c>default(T)</c>, not to its initializer (decision 29h):
    /// a missing <c>version</c> loads as 0. Which pipeline to build depends on whether <see cref="Pipeline"/> is
    /// present, not on the version, so an older file without one is still read the old way. The enums default
    /// to their first member, which is already their default.
    /// </summary>
    public AppSettings Repaired() => this with
    {
        Version = Version <= 0 ? CurrentVersion : Version,
    };
}
