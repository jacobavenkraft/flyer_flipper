using FlyerFlipper.Core.Export;

namespace FlyerFlipper.Tests.Pipeline;

public class ImageFileFormatTests
{
    [Theory]
    [InlineData("a.jpg", ImageFileFormat.Jpeg)]
    [InlineData("a.JPEG", ImageFileFormat.Jpeg)]
    [InlineData("a.png", ImageFileFormat.Png)]
    [InlineData("a.Bmp", ImageFileFormat.Bmp)]
    [InlineData("a.webp", ImageFileFormat.Webp)]
    [InlineData("archive.tar.png", ImageFileFormat.Png)]
    public void TryFromPath_RecognisesEveryReadableExtension(string path, ImageFileFormat expected)
    {
        Assert.True(ImageFileFormats.TryFromPath(path, out var format));
        Assert.Equal(expected, format);
    }

    [Theory]
    [InlineData("a.tif")]
    [InlineData("a")]
    [InlineData("a.png.bak")]
    [InlineData("")]
    [InlineData(null)]
    public void TryFromPath_RejectsAnythingElse(string? path)
        => Assert.False(ImageFileFormats.TryFromPath(path, out _));

    [Fact]
    public void EveryFormat_HasAnExtensionThatMapsBackToIt()
    {
        foreach (var format in ImageFileFormats.All)
        {
            Assert.True(ImageFileFormats.TryFromPath("x" + ImageFileFormats.Extension(format), out var back));
            Assert.Equal(format, back);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void EncodeOptions_AcceptTheWholeQualityScale(int quality)
        => Assert.Equal(quality, new ImageEncodeOptions(ImageFileFormat.Jpeg, quality).Quality);

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void EncodeOptions_RejectAQualityOffTheScale(int quality)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new ImageEncodeOptions(ImageFileFormat.Jpeg, quality));

    [Fact]
    public void EncodeOptions_RejectAnUndefinedFormat()
        => Assert.Throws<ArgumentOutOfRangeException>(() => new ImageEncodeOptions((ImageFileFormat)99));
}
