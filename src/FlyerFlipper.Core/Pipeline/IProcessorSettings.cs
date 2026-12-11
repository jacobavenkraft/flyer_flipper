namespace FlyerFlipper.Core.Pipeline;

/// <summary>
/// Marks a <see cref="ProcessorSettings{TOptions}"/> without its options type, so a step's settings can sit in
/// the mixed step list (decision 32a). Whoever uses them casts back to the type its processor type id implies.
/// </summary>
public interface IProcessorSettings
{
}
