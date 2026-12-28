using System.Text.Json;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Imaging.Processors;

namespace FlyerFlipper.Tests.Settings;

public class BlockDisplacementSettingsTests
{
    [Fact]
    public void SettingsId_IsStable()
    {
        using var processor = new BlockDisplacementProcessor(new ProcessorSettings<BlockDisplacementOptions>(new BlockDisplacementOptions()));

        // Changing this orphans users' saved settings.
        Assert.Equal("flyerflipper.blockdisplacement", processor.SettingsId);
    }

    [Fact]
    public void JsonRoundTrip()
    {
        var options = new BlockDisplacementOptions(150, 2.5, 20, 0.4, -7);
        using var from = new BlockDisplacementProcessor(new ProcessorSettings<BlockDisplacementOptions>(options));
        var target = new ProcessorSettings<BlockDisplacementOptions>(new BlockDisplacementOptions());
        using var to = new BlockDisplacementProcessor(target);

        var json = from.GetSettingsJson();
        using var document = JsonDocument.Parse(json);

        Assert.Equal(
            ["blockHeightPercent", "blockWidthPercent", "coveragePercent", "distancePercent", "seed"],
            document.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.True(to.TryApplySettingsJson(json));
        Assert.Equal(options, target.Current);
    }

    [Fact]
    public void MissingJsonProperties_TakeTheirDefaults()
    {
        var settings = new ProcessorSettings<BlockDisplacementOptions>(new BlockDisplacementOptions(90, 5, 3, 2, 3));
        using var processor = new BlockDisplacementProcessor(settings);

        Assert.True(processor.TryApplySettingsJson("""{"seed":5}"""));

        Assert.Equal(new BlockDisplacementOptions(20, 12, 6, 15, 5), settings.Current);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{"distancePercent":"far"}""")]
    [InlineData("""{"distancePercent":-1}""")]
    [InlineData("""{"coveragePercent":-1}""")]
    [InlineData("""{"blockWidthPercent":-1}""")]
    [InlineData("""{"blockHeightPercent":-1}""")]
    public void InvalidJson_IsRejected_LeavingSettingsUnchanged(string json)
    {
        var original = new BlockDisplacementOptions(50, 1, 2, 3, 8);
        var settings = new ProcessorSettings<BlockDisplacementOptions>(original);
        using var processor = new BlockDisplacementProcessor(settings);

        Assert.False(processor.TryApplySettingsJson(json));

        Assert.Equal(original, settings.Current);
    }

    [Fact]
    public void OnlyIncoherentValuesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BlockDisplacementOptions(coveragePercent: double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BlockDisplacementOptions(blockWidthPercent: double.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BlockDisplacementOptions(blockHeightPercent: double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BlockDisplacementOptions(distancePercent: double.PositiveInfinity));
        Assert.Equal(9000, new BlockDisplacementOptions(coveragePercent: 9000).CoveragePercent);
        Assert.Equal(400, new BlockDisplacementOptions(blockWidthPercent: 400).BlockWidthPercent);
    }
}
