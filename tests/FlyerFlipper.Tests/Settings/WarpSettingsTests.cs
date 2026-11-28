using System.Text.Json;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Imaging.Processors;

namespace FlyerFlipper.Tests.Settings;

public class WarpSettingsTests
{
    [Fact]
    public void SettingsId_IsStable()
    {
        using var processor = new WarpProcessor(new ProcessorSettings<WarpOptions>(new WarpOptions()));

        // Changing this orphans users' saved settings.
        Assert.Equal("flyerflipper.warp", processor.SettingsId);
    }

    [Fact]
    public void JsonRoundTrip()
    {
        using var from = new WarpProcessor(new ProcessorSettings<WarpOptions>(
            new WarpOptions(true, horizontalOffsetPercent: -40, verticalOffsetPercent: 25, radiusPercent: 150, intensityDegrees: -270)));
        var target = new ProcessorSettings<WarpOptions>(new WarpOptions());
        using var to = new WarpProcessor(target);

        var json = from.GetSettingsJson();
        using var document = JsonDocument.Parse(json);

        Assert.Equal(-40, document.RootElement.GetProperty("horizontalOffsetPercent").GetDouble());
        Assert.Equal(25, document.RootElement.GetProperty("verticalOffsetPercent").GetDouble());
        Assert.Equal(150, document.RootElement.GetProperty("radiusPercent").GetDouble());
        Assert.True(to.TryApplySettingsJson(json));
        Assert.Equal(
            new WarpOptions(true, horizontalOffsetPercent: -40, verticalOffsetPercent: 25, radiusPercent: 150, intensityDegrees: -270),
            target.Current);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"enabled":"yes"}""")]
    [InlineData("""{"enabled":true,"radiusPercent":0}""")]          // nothing left to twist
    [InlineData("""{"enabled":true,"intensityDegrees":99999999999}""")]  // does not fit an int
    [InlineData("""{"enabled":true,"intensityDegrees":1.5}""")]   // whole degrees only
    public void InvalidJson_IsRejected_LeavingSettingsUnchanged(string json)
    {
        var original = new WarpOptions(true, 10, 20, 100, 90);
        var settings = new ProcessorSettings<WarpOptions>(original);
        using var processor = new WarpProcessor(settings);
        var raised = 0;
        processor.SettingsChanged += (_, _) => raised++;

        Assert.False(processor.TryApplySettingsJson(json));

        Assert.Equal(original, settings.Current);
        Assert.Equal(0, raised);
    }

    [Theory]
    [InlineData(5000)]
    [InlineData(-5000)]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void AnyAmountOfTwistIsAccepted(int degrees)
    {
        // No cap: winding it far past a few turns is a look, not a mistake.
        Assert.Equal(degrees, new WarpOptions(true, intensityDegrees: degrees).IntensityDegrees);
    }

    [Theory]
    [InlineData(false, 180, false)]
    [InlineData(true, 0, false)]
    [InlineData(true, -90, true)]
    public void HasEffect_NeedsEnablingAndANonZeroTwist(bool enabled, int degrees, bool expected)
    {
        Assert.Equal(expected, new WarpOptions(enabled, intensityDegrees: degrees).HasEffect);
    }

    [Fact]
    public void MovingTheCentreWhileDisabled_DoesNotAskForReprocessing()
    {
        var settings = new ProcessorSettings<WarpOptions>(new WarpOptions());
        using var processor = new WarpProcessor(settings);
        var raised = 0;
        processor.SettingsChanged += (_, _) => raised++;

        settings.Update(new WarpOptions(enabled: false, horizontalOffsetPercent: 50));

        Assert.Equal(0, raised);
    }

    [Fact]
    public void EnablingWithATwist_AsksForReprocessing()
    {
        var settings = new ProcessorSettings<WarpOptions>(new WarpOptions(intensityDegrees: 90));
        using var processor = new WarpProcessor(settings);
        var raised = 0;
        processor.SettingsChanged += (_, _) => raised++;

        settings.Update(new WarpOptions(enabled: true, intensityDegrees: 90));

        Assert.Equal(1, raised);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void NonFinitePercentages_AreRejected(double percent)
    {
        // A NaN would turn every sample coordinate into NaN and blank the image.
        Assert.Throws<ArgumentOutOfRangeException>(() => new WarpOptions(true, horizontalOffsetPercent: percent));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WarpOptions(true, verticalOffsetPercent: percent));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WarpOptions(true, radiusPercent: percent));
    }

    [Theory]
    [InlineData(5000)]
    [InlineData(-5000)]
    [InlineData(1e9)]
    public void AnyFiniteOffsetIsAccepted(double percent)
    {
        // No cap for taste: putting the centre far outside the image is a legitimate thing to ask for.
        Assert.Equal(percent, new WarpOptions(true, horizontalOffsetPercent: percent).HorizontalOffsetPercent);
        Assert.Equal(percent, new WarpOptions(true, verticalOffsetPercent: percent).VerticalOffsetPercent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ANonPositiveRadiusIsRejected(double percent)
    {
        // Not a big swirl or a small one — not a circle at all.
        Assert.Throws<ArgumentOutOfRangeException>(() => new WarpOptions(true, radiusPercent: percent));
    }

    [Fact]
    public void RadiusDefaultsToTheLargestCircleThatFits()
    {
        Assert.Equal(100, new WarpOptions().RadiusPercent);
    }

    [Fact]
    public void DefaultOrder_PutsWarpAfterRotateAndBeforeResize()
    {
        // Pins the shipped default, not a constraint. Warping before the resize keeps its offsets
        // measured in the image's own full-size pixels.
        Assert.True(ProcessorOrder.Rotate < ProcessorOrder.Warp);
        Assert.True(ProcessorOrder.Warp < ProcessorOrder.Resize);
    }
}
