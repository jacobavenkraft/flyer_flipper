using System.Text.Json;

namespace FlyerFlipper.Core.Settings;

/// <summary>One pipeline step as saved (decision 32): its id, its processor type and that type's options.</summary>
/// <param name="Id">The step's id; the selected step is restored by it.</param>
/// <param name="Type">The processor type id, e.g. <c>flyerflipper.warp</c>.</param>
/// <param name="Options">The processor's own settings JSON, opaque to everything but the processor.</param>
public sealed record PipelineStepSettings(Guid Id, string Type, JsonElement Options);
