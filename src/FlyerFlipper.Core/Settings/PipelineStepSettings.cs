using System.Text.Json;
using System.Text.Json.Serialization;

namespace FlyerFlipper.Core.Settings;

/// <summary>
/// One pipeline step as saved (decision 32): its id, its processor type, whether it is on, that type's options,
/// and the name the user gave it, if any.
/// </summary>
/// <param name="Id">The step's id; the selected step is restored by it.</param>
/// <param name="Type">The processor type id, e.g. <c>flyerflipper.warp</c>.</param>
/// <param name="Enabled">
/// Whether the step runs (decision 32c). Null in files written before Slice 18b, where it was the options'
/// own <c>enabled</c>; it is read from there instead.
/// </param>
/// <param name="Options">The processor's own settings JSON, opaque to everything but the processor.</param>
/// <param name="Label">
/// The step's own name (decision 32f): a number given when its type was already in the list ("Warp 2"), or one
/// the user typed. Null, and left out of the file, when the step goes by its type's name.
/// </param>
public sealed record PipelineStepSettings(
    Guid Id,
    string Type,
    bool? Enabled,
    JsonElement Options,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Label = null);
