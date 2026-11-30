using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Source;

namespace FlyerFlipper.Tests.Source;

public class SourceSettingsTests
{
    [Fact]
    public void Defaults_GiveTheDefaultQuery()
    {
        Assert.Equal(new ImageSourceQuery(@"C:\flyers"), new SourceSettings().ToQuery(@"C:\flyers"));
    }

    [Fact]
    public void ToQuery_CarriesSubfoldersFormatsAndNames()
    {
        var settings = new SourceSettings(true, [ImageFileFormat.Png, ImageFileFormat.Jpeg], "IMG_*");

        Assert.Equal(new ImageSourceQuery(@"C:\flyers", true, "*.jpg;*.jpeg;*.png", "IMG_*"), settings.ToQuery(@"C:\flyers"));
    }

    [Fact]
    public void ToQuery_NoFormats_GivesABlankFormatWildcard()
    {
        Assert.Equal(string.Empty, new SourceSettings(Formats: []).ToQuery(@"C:\flyers").FormatWildcard);
    }

    [Fact]
    public void Normalized_OrdersAndDeduplicatesFormats_AndDropsUnknownOnes()
    {
        var settings = new SourceSettings(Formats: [ImageFileFormat.Webp, (ImageFileFormat)99, ImageFileFormat.Png, ImageFileFormat.Webp]);

        Assert.Equal([ImageFileFormat.Png, ImageFileFormat.Webp], settings.Normalized().Formats);
    }

    [Fact]
    public void Normalized_NullFormats_MeansAll()
    {
        Assert.Equal(ImageFileFormats.All, new SourceSettings().Normalized().Formats);
    }

    [Theory]
    [InlineData("", "*")]
    [InlineData("   ", "*")]
    [InlineData("  IMG_*  ", "IMG_*")]
    public void Normalized_TrimsNames_AndBlankMeansEverything(string names, string expected)
    {
        Assert.Equal(expected, new SourceSettings(NameWildcard: names).Normalized().NameWildcard);
    }

    [Fact]
    public void Equality_ComparesFormatsByContent_WithNullMeaningAll()
    {
        Assert.Equal(new SourceSettings(Formats: [ImageFileFormat.Png]), new SourceSettings(Formats: [ImageFileFormat.Png]));
        Assert.Equal(new SourceSettings(), new SourceSettings(Formats: ImageFileFormats.All.ToArray()));
        Assert.Equal(new SourceSettings().GetHashCode(), new SourceSettings(Formats: ImageFileFormats.All.ToArray()).GetHashCode());
        Assert.NotEqual(new SourceSettings(Formats: [ImageFileFormat.Png]), new SourceSettings(Formats: []));
        Assert.NotEqual(new SourceSettings(), new SourceSettings(IncludeSubfolders: true));
        Assert.NotEqual(new SourceSettings(), new SourceSettings(NameWildcard: "IMG_*"));
    }

    [Fact]
    public void DisplayText_ListsCheckedFormatsInOrder_OrNone()
    {
        Assert.Equal("JPG, PNG, BMP, WebP", SourceFormats.DisplayText(ImageFileFormats.All));
        Assert.Equal("PNG, WebP", SourceFormats.DisplayText([ImageFileFormat.Webp, ImageFileFormat.Png]));
        Assert.Equal("None", SourceFormats.DisplayText([]));
    }

    [Fact]
    public void ToWildcard_AllFormats_IsTheDefaultWildcard()
    {
        Assert.Equal(ImageSourceQuery.DefaultFormatWildcard, SourceFormats.ToWildcard(ImageFileFormats.All));
    }

    [Fact]
    public void DisplayName_IsTheRelativePath_ElseTheFileName()
    {
        Assert.Equal(Path.Combine("2024", "a.png"), new ImageReference(@"C:\f\2024\a.png", Path.Combine("2024", "a.png")).DisplayName);
        Assert.Equal("a.png", new ImageReference(Path.Combine("f", "a.png")).DisplayName);
    }
}
