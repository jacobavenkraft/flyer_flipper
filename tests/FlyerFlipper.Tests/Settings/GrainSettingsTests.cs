using System.Text.Json;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Imaging.Processors;

namespace FlyerFlipper.Tests.Settings;

public class GrainSettingsTests
{
    [Fact]
    public void SettingsId_IsStable()
    {
        using var processor = new GrainProcessor(new ProcessorSettings<GrainOptions>(new GrainOptions()));

        // Changing this orphans users' saved settings.
        Assert.Equal("flyerflipper.grain", processor.SettingsId);
    }

    [Fact]
    public void JsonRoundTrip()
    {
        var options = new GrainOptions(amountPercent: 150, sizePercent: 0.25, isColored: true, seed: -7);
        using var from = new GrainProcessor(new ProcessorSettings<GrainOptions>(options));
        var target = new ProcessorSettings<GrainOptions>(new GrainOptions());
        using var to = new GrainProcessor(target);

        var json = from.GetSettingsJson();
        using var document = JsonDocument.Parse(json);

        Assert.Equal(
            ["amountPercent", "isColored", "seed", "sizePercent"],
            document.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.True(to.TryApplySettingsJson(json));
        Assert.Equal(options, target.Current);
    }

    [Fact]
    public void MissingJsonProperties_TakeTheirDefaults()
    {
        var settings = new ProcessorSettings<GrainOptions>(new GrainOptions(90, 5, true, 3));
        using var processor = new GrainProcessor(settings);

        Assert.True(processor.TryApplySettingsJson("""{"seed":5}"""));

        Assert.Equal(new GrainOptions(seed: 5), settings.Current);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{"amountPercent":"lots"}""")]
    [InlineData("""{"sizePercent":-1}""")]
    [InlineData("""{"seed":1.5}""")]
    public void InvalidJson_IsRejected_LeavingSettingsUnchanged(string json)
    {
        var original = new GrainOptions(30, 1, true, 8);
        var settings = new ProcessorSettings<GrainOptions>(original);
        using var processor = new GrainProcessor(settings);

        Assert.False(processor.TryApplySettingsJson(json));

        Assert.Equal(original, settings.Current);
    }

    [Fact]
    public void OnlyIncoherentValuesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new GrainOptions(amountPercent: double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GrainOptions(sizePercent: double.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => new GrainOptions(sizePercent: -0.1));
        Assert.Equal(-9000, new GrainOptions(amountPercent: -9000).AmountPercent);
        Assert.Equal(400, new GrainOptions(sizePercent: 400).SizePercent);
    }
}
