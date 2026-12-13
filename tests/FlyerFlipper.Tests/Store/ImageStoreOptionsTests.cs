using FlyerFlipper.Core.Settings;
using FlyerFlipper.Core.Store;

namespace FlyerFlipper.Tests.Store;

public class ImageStoreOptionsTests
{
    private const long MB = 1024 * 1024;

    [Fact]
    public void TheDefaultCache_Is256MB()
        => Assert.Equal(256 * MB, new ImageStoreOptions().ThumbnailCacheBytes);

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-5)]
    public void NoUsableValueInTheFile_KeepsTheDefault(int? megabytes)
        => Assert.Equal(256 * MB, ImageStoreOptions.From(new ThumbnailSettings { CacheMegabytes = megabytes }).ThumbnailCacheBytes);

    [Fact]
    public void NoSectionInTheFile_KeepsEveryDefault()
        => Assert.Equal(new ImageStoreOptions(), ImageStoreOptions.From(null));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(64, 64)]
    [InlineData(1_000_000, ImageStoreOptions.MaxCacheMegabytes)]
    public void TheFilesValue_SetsTheCache_UpToTheLimit(int megabytes, int expected)
    {
        var options = ImageStoreOptions.From(new ThumbnailSettings { CacheMegabytes = megabytes });

        Assert.Equal(expected * MB, options.ThumbnailCacheBytes);
        Assert.Equal(new ImageStoreOptions().ThumbnailMaxEdge, options.ThumbnailMaxEdge); // the rest stay default
    }
}
