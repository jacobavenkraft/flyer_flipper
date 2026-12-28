namespace FlyerFlipper.Core.Pipeline;

/// <summary>
/// A processor that puts pixels in other places (or changes how many there are), rather than only changing their
/// colours. When a later step needs the original image, the pipeline applies this one to the original as well, so
/// that the two stay lined up pixel by pixel (decision 36c).
/// </summary>
/// <remarks>
/// Where pixels go may depend on the settings, the image's size and its metadata, but not on its colours: the
/// original can have other colours than the image by then.
/// </remarks>
public interface IPixelMovingProcessor : IImageProcessor
{
}
