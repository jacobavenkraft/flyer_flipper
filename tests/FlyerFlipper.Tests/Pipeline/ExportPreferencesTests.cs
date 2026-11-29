using FlyerFlipper.Core.Export;

namespace FlyerFlipper.Tests.Pipeline;

public class ExportPreferencesTests
{
    [Fact]
    public void Defaults_AreSameAsSource_AtQuality90()
        => Assert.Equal(new ExportSettings { OutputFolder = null, Format = null, Quality = 90 }, new ExportPreferences().Current);

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void AnOutOfRangeQuality_FallsBackToTheDefault(int quality)
        => Assert.Equal(90, new ExportPreferences { Current = new ExportSettings { Quality = quality } }.Current.Quality);

    [Fact]
    public void AnUnknownFormat_FallsBackToSameAsSource()
        => Assert.Null(new ExportPreferences { Current = new ExportSettings { Format = (ImageFileFormat)42 } }.Current.Format);

    [Fact]
    public void ABlankFolder_IsNoFolder()
        => Assert.Null(new ExportPreferences { Current = new ExportSettings { OutputFolder = "  " } }.Current.OutputFolder);

    [Fact]
    public void ABlankSaveFolder_IsNoFolder()
        => Assert.Null(new ExportPreferences { Current = new ExportSettings { SaveFolder = "  " } }.Current.SaveFolder);

    [Fact]
    public void Changed_IsRaisedOnlyForARealChange()
    {
        var preferences = new ExportPreferences();
        var raised = 0;
        preferences.Changed += (_, _) => raised++;

        preferences.Current = new ExportSettings();
        Assert.Equal(0, raised);

        preferences.Current = new ExportSettings { Quality = 50 };
        preferences.Current = new ExportSettings { Quality = 50 };
        Assert.Equal(1, raised);
    }

    [Theory]
    [InlineData(null, "a.jpeg", ImageFileFormat.Jpeg)]
    [InlineData(null, "a.webp", ImageFileFormat.Webp)]
    [InlineData(null, "a.gif", ImageFileFormat.Png)]
    [InlineData(ImageFileFormat.Bmp, "a.jpeg", ImageFileFormat.Bmp)]
    public void FormatFor_IsTheChosenFormat_ElseTheSourcesOwn_ElsePng(ImageFileFormat? chosen, string source, ImageFileFormat expected)
        => Assert.Equal(expected, new ExportPreferences { Current = new ExportSettings { Format = chosen } }.FormatFor(source));
}
