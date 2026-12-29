using FlyerFlipper.Core.Imaging;

namespace FlyerFlipper.Core.Processors;

/// <summary>
/// What resizing does to one image: the part of it that is used (all of it, except when cropping), and the size that
/// part becomes.
/// </summary>
public readonly record struct ResizePlan(int CropX, int CropY, int CropWidth, int CropHeight, int Width, int Height)
{
    /// <summary>Works out the plan for a <paramref name="width"/> x <paramref name="height"/> image.</summary>
    /// <param name="previewEdge">
    /// Set when the result is only for a thumbnail with this longest edge (<see cref="Pipeline.ProcessedImage.PreviewEdge"/>).
    /// The result then has the right proportions but is never enlarged past that edge, and a percentage, which changes
    /// no proportions, does nothing: the image may already have been decoded smaller than it is.
    /// </param>
    public static ResizePlan For(ResizeOptions options, int width, int height, int? previewEdge = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);

        var (cropWidth, cropHeight) = (width, height);
        int newWidth, newHeight;
        switch (options.Mode)
        {
            case ResizeMode.Fit:
                (newWidth, newHeight) = ThumbnailSizing.FitWithin(width, height, options.MaxWidth, options.MaxHeight);
                break;

            case ResizeMode.FitAllowEnlarging:
                (newWidth, newHeight) = Scale(
                    width, height, Math.Min((double)options.MaxWidth / width, (double)options.MaxHeight / height));
                break;

            case ResizeMode.Stretch:
                (newWidth, newHeight) = (options.MaxWidth, options.MaxHeight);
                break;

            case ResizeMode.FillAndCrop:
                (newWidth, newHeight) = (options.MaxWidth, options.MaxHeight);
                var fill = Math.Max((double)newWidth / width, (double)newHeight / height);
                cropWidth = Math.Clamp((int)Math.Round(newWidth / fill), 1, width);
                cropHeight = Math.Clamp((int)Math.Round(newHeight / fill), 1, height);
                break;

            case ResizeMode.Percentage:
                (newWidth, newHeight) = previewEdge is null ? Scale(width, height, options.Percent / 100.0) : (width, height);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(options), options.Mode, "Not a resize mode.");
        }

        // An image that stays or shrinks is cheap as it is; only an enlarged one is held to the preview's size.
        if (previewEdge is { } edge && (newWidth > width || newHeight > height))
        {
            (newWidth, newHeight) = ThumbnailSizing.Fit(newWidth, newHeight, edge);
        }

        return new ResizePlan((width - cropWidth) / 2, (height - cropHeight) / 2, cropWidth, cropHeight, newWidth, newHeight);
    }

    /// <summary>True when a <paramref name="width"/> x <paramref name="height"/> image stays exactly as it is.</summary>
    public bool Keeps(int width, int height)
        => (CropWidth, CropHeight) == (width, height) && (Width, Height) == (width, height);

    /// <summary>Scales both sides alike, holding the longer one to <see cref="ResizeOptions.MaxDimension"/>.</summary>
    private static (int Width, int Height) Scale(int width, int height, double scale)
    {
        scale = Math.Min(scale, (double)ResizeOptions.MaxDimension / Math.Max(width, height));
        return (Math.Max(1, (int)Math.Round(width * scale)), Math.Max(1, (int)Math.Round(height * scale)));
    }
}
