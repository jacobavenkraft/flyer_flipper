using System.Text.Json;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Imaging.Processors;

namespace FlyerFlipper.Tests.Settings;

public class GlitchBandsSettingsTests
{
    [Fact]
    public void SettingsId_IsStable()
    {
        using var processor = new GlitchBandsProcessor(new ProcessorSettings<GlitchBandsOptions>(new GlitchBandsOptions()));

        // Changing this orphans users' saved settings.
        Assert.Equal("flyerflipper.glitchbands", processor.SettingsId);
    }

    [Fact]
    public void JsonRoundTrip()
    {
        var options = new GlitchBandsOptions(55, 2.5, -20, 0.4, BandOrientation.Vertical, -7);
        using var from = new GlitchBandsProcessor(new ProcessorSettings<GlitchBandsOptions>(options));
        var target = new ProcessorSettings<GlitchBandsOptions>(new GlitchBandsOptions());
        using var to = new GlitchBandsProcessor(target);

        var json = from.GetSettingsJson();
        using var document = JsonDocument.Parse(json);

        Assert.Equal(
            ["bandSizePercent", "colorSplitPercent", "coveragePercent", "orientation", "seed", "shiftPercent"],
            document.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal("Vertical", document.RootElement.GetProperty("orientation").GetString());
        Assert.True(to.TryApplySettingsJson(json));
        Assert.Equal(options, target.Current);
    }

    [Fact]
    public void MissingJsonProperties_TakeTheirDefaults()
    {
        var settings = new ProcessorSettings<GlitchBandsOptions>(new GlitchBandsOptions(90, 5, 3, 2, BandOrientation.Vertical, 3));
        using var processor = new GlitchBandsProcessor(settings);

        Assert.True(processor.TryApplySettingsJson("""{"seed":5}"""));

        Assert.Equal(new GlitchBandsOptions(30, 4, 10, 1, BandOrientation.Horizontal, 5), settings.Current);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{"shiftPercent":"far"}""")]
    [InlineData("""{"coveragePercent":-1}""")]
    [InlineData("""{"bandSizePercent":-1}""")]
    [InlineData("""{"orientation":"Diagonal"}""")]
    [InlineData("""{"orientation":7}""")]
    public void InvalidJson_IsRejected_LeavingSettingsUnchanged(string json)
    {
        var original = new GlitchBandsOptions(50, 1, 2, 3, BandOrientation.Vertical, 8);
        var settings = new ProcessorSettings<GlitchBandsOptions>(original);
        using var processor = new GlitchBandsProcessor(settings);

        Assert.False(processor.TryApplySettingsJson(json));

        Assert.Equal(original, settings.Current);
    }

    [Fact]
    public void OnlyIncoherentValuesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GlitchBandsOptions(coveragePercent: double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GlitchBandsOptions(bandSizePercent: double.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GlitchBandsOptions(shiftPercent: double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GlitchBandsOptions(colorSplitPercent: double.NegativeInfinity));
        Assert.Equal(-9000, new GlitchBandsOptions(shiftPercent: -9000).ShiftPercent);
        Assert.Equal(400, new GlitchBandsOptions(coveragePercent: 400).CoveragePercent);
    }
}
