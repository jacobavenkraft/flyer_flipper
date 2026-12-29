using System.Text.Json;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Imaging.Processors;

namespace FlyerFlipper.Tests.Settings;

public class ProcessorSettingsJsonTests
{
    [Fact]
    public void SettingsIds_AreStableAndDistinct()
    {
        using var grayscale = new GrayscaleProcessor(new ProcessorSettings<GrayscaleOptions>(new GrayscaleOptions()));
        using var resize = new ResizeProcessor(new ProcessorSettings<ResizeOptions>(new ResizeOptions()));

        // Changing these orphans users' saved settings.
        Assert.Equal("flyerflipper.grayscale", grayscale.SettingsId);
        Assert.Equal("flyerflipper.resize", resize.SettingsId);
    }

    [Fact]
    public void Grayscale_JsonRoundTrip()
    {
        var source = new ProcessorSettings<GrayscaleOptions>(new GrayscaleOptions());
        using var from = new GrayscaleProcessor(source);
        var target = new ProcessorSettings<GrayscaleOptions>(new GrayscaleOptions());
        using var to = new GrayscaleProcessor(target);

        var json = from.GetSettingsJson();

        Assert.Equal("{}", json);
        Assert.True(to.TryApplySettingsJson(json));
        Assert.Equal(new GrayscaleOptions(), target.Current);
    }

    [Fact]
    public void Resize_JsonRoundTrip()
    {
        using var from = new ResizeProcessor(new ProcessorSettings<ResizeOptions>(new ResizeOptions(640, 480)));
        var target = new ProcessorSettings<ResizeOptions>(new ResizeOptions());
        using var to = new ResizeProcessor(target);

        var json = from.GetSettingsJson();
        using var document = JsonDocument.Parse(json);

        Assert.Equal(640, document.RootElement.GetProperty("maxWidth").GetInt32());
        Assert.True(to.TryApplySettingsJson(json));
        Assert.Equal(new ResizeOptions(640, 480), target.Current);
    }

    [Fact]
    public void Resize_ModeAndPercent_RoundTrip()
    {
        var options = new ResizeOptions(640, 480, ResizeMode.FillAndCrop, 150);
        using var from = new ResizeProcessor(new ProcessorSettings<ResizeOptions>(options));
        var target = new ProcessorSettings<ResizeOptions>(new ResizeOptions());
        using var to = new ResizeProcessor(target);

        Assert.True(to.TryApplySettingsJson(from.GetSettingsJson()));

        Assert.Equal(options, target.Current);
    }

    [Fact]
    public void Resize_SavedBeforeTheModes_StillFitsWithoutEnlarging()
    {
        var settings = new ProcessorSettings<ResizeOptions>(new ResizeOptions(1, 1, ResizeMode.Stretch));
        using var processor = new ResizeProcessor(settings);

        Assert.True(processor.TryApplySettingsJson("""{"maxWidth":640,"maxHeight":480}"""));

        Assert.Equal(new ResizeOptions(640, 480, ResizeMode.Fit), settings.Current);
    }

    [Fact]
    public void Apply_RaisesSettingsChanged_SoProcessedImagesRefresh()
    {
        using var processor = new ResizeProcessor(new ProcessorSettings<ResizeOptions>(new ResizeOptions()));
        var raised = 0;
        processor.SettingsChanged += (_, _) => raised++;

        processor.TryApplySettingsJson("""{"maxWidth":300}""");

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Apply_MissingProperties_UseOptionDefaults()
    {
        var settings = new ProcessorSettings<ResizeOptions>(new ResizeOptions(100, 100));
        using var processor = new ResizeProcessor(settings);

        Assert.True(processor.TryApplySettingsJson("{}"));

        Assert.Equal(new ResizeOptions(800, 800), settings.Current);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"maxWidth":"yes"}""")]
    [InlineData("""{"maxWidth":0}""")]       // rejected by ResizeOptions validation
    [InlineData("""{"maxHeight":999999}""")]
    [InlineData("""{"mode":"sideways"}""")]
    [InlineData("""{"mode":42}""")]
    [InlineData("""{"percent":0}""")]
    public void Resize_InvalidJson_IsRejected_LeavingSettingsUnchanged(string json)
    {
        var settings = new ProcessorSettings<ResizeOptions>(new ResizeOptions(640, 480));
        using var processor = new ResizeProcessor(settings);
        var raised = 0;
        processor.SettingsChanged += (_, _) => raised++;

        Assert.False(processor.TryApplySettingsJson(json));

        Assert.Equal(new ResizeOptions(640, 480), settings.Current);
        Assert.Equal(0, raised);
    }
}
