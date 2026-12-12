using System.Text.Json;

namespace FlyerFlipper.Core.Settings;

/// <summary>One pipeline step as saved (decision 32): its id, its processor type, whether it is on, and that type's options.</summary>
/// <param name="Id">The step's id; the selected step is restored by it.</param>
/// <param name="Type">The processor type id, e.g. <c>flyerflipper.warp</c>.</param>
/// <param name="Enabled">
/// Whether the step runs (decision 32c). Null in files written before Slice 18b, where it was the options'
/// own <c>enabled</c>; it is read from there instead.
/// </param>
/// <param name="Options">The processor's own settings JSON, opaque to everything but the processor.</param>
public sealed record PipelineStepSettings(Guid Id, string Type, bool? Enabled, JsonElement Options);
