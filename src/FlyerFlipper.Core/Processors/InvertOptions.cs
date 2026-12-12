namespace FlyerFlipper.Core.Processors;

/// <summary>
/// Options for the invert processor: replace each colour with its opposite. Transparency is unchanged.
/// </summary>
/// <remarks>No options: whether it runs is its step's on/off (decision 32c).</remarks>
public sealed record InvertOptions;
