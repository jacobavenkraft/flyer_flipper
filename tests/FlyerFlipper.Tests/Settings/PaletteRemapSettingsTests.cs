using System.Text.Json;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Imaging.Processors;

namespace FlyerFlipper.Tests.Settings;

public class PaletteRemapSettingsTests
{
    private static readonly RgbColor Red = new(200, 16, 32);
    private static readonly RgbColor Blue = new(24, 80, 208);

    [Fact]
    public void SettingsId_IsStable()
    {
        using var processor = new PaletteRemapProcessor(new ProcessorSettings<PaletteRemapOptions>(new PaletteRemapOptions()), new PaletteDetector());

        // Changing this orphans users' saved settings.
        Assert.Equal("flyerflipper.paletteremap", processor.SettingsId);
    }

    [Fact]
    public void JsonRoundTrip()
    {
        var options = new PaletteRemapOptions([new(Red, Blue), new(new RgbColor(1, 2, 3)), new(Blue, Red, keep: true)], 22.5, PaletteBrightness.KeepOriginal, PaletteMatching.ImageSoFar, PaletteSource.AdjustPerImage);
        using var from = new PaletteRemapProcessor(new ProcessorSettings<PaletteRemapOptions>(options), new PaletteDetector());
        var target = new ProcessorSettings<PaletteRemapOptions>(new PaletteRemapOptions());
        using var to = new PaletteRemapProcessor(target, new PaletteDetector());

        var json = from.GetSettingsJson();
        using var document = JsonDocument.Parse(json);

        Assert.Equal(
            ["brightness", "colors", "matchColorsIn", "sourcePalette", "tolerancePercent"],
            document.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        var colors = document.RootElement.GetProperty("colors");
        Assert.Equal(("#C81020", "#1850D0"), (colors[0].GetProperty("source").GetString(), colors[0].GetProperty("target").GetString()));
        Assert.Equal(JsonValueKind.Null, colors[1].GetProperty("target").ValueKind);
        Assert.Equal([false, true, true], colors.EnumerateArray().Select(c => c.GetProperty("keep").GetBoolean()));
        Assert.Equal("#C81020", colors[2].GetProperty("target").GetString());
        Assert.Equal(3, colors[2].EnumerateObject().Count());
        Assert.True(to.TryApplySettingsJson(json));
        Assert.Equal(options, target.Current);
    }

    [Fact]
    public void ScannedRanges_AreSaved_AndRowsWithoutOneDontMentionIt()
    {
        var options = new PaletteRemapOptions(
            [new(Red, Blue, range: new PaletteRange(new RgbColor(90, 0, 0), new RgbColor(250, 80, 90), 2.5)), new(Blue)],
            sourcePalette: PaletteSource.AverageOfImages);
        using var from = new PaletteRemapProcessor(new ProcessorSettings<PaletteRemapOptions>(options), new PaletteDetector());
        var target = new ProcessorSettings<PaletteRemapOptions>(new PaletteRemapOptions());
        using var to = new PaletteRemapProcessor(target, new PaletteDetector());

        var json = from.GetSettingsJson();
        using var document = JsonDocument.Parse(json);

        Assert.Equal("AverageOfImages", document.RootElement.GetProperty("sourcePalette").GetString(), ignoreCase: true);
        var colors = document.RootElement.GetProperty("colors");
        Assert.Equal("""{"darkest":"#5A0000","lightest":"#FA505A","spreadPercent":2.5}""", JsonSerializer.Serialize(colors[0].GetProperty("range")));
        Assert.False(colors[1].TryGetProperty("range", out _));
        Assert.True(to.TryApplySettingsJson(json));
        Assert.Equal(options, target.Current);
        Assert.NotEqual(new PaletteRemapOptions([new(Red, Blue), new(Blue)], sourcePalette: PaletteSource.AverageOfImages), target.Current);
    }

    [Fact]
    public void StepsSavedBeforeKeepWasItsOwnValue_StillLoad()
    {
        var settings = new ProcessorSettings<PaletteRemapOptions>(new PaletteRemapOptions([]));
        using var processor = new PaletteRemapProcessor(settings, new PaletteDetector());

        Assert.True(processor.TryApplySettingsJson(
            """{"colors":[{"source":"#C81020","target":"#1850D0"},{"source":"#000000","target":null}]}"""));

        Assert.Equal([new(Red, Blue), new(new RgbColor(0, 0, 0))], settings.Current.Colors);
        Assert.Equal([false, true], settings.Current.Colors.Select(c => c.Keep));
        Assert.Equal(PaletteMatching.OriginalImage, settings.Current.MatchColorsIn); // nor did they have these
        Assert.Equal(PaletteSource.Fixed, settings.Current.SourcePalette);
    }

    [Fact]
    public void MissingJsonProperties_TakeTheirDefaults_ButAnEmptyListStaysEmpty()
    {
        var settings = new ProcessorSettings<PaletteRemapOptions>(new PaletteRemapOptions([], 90, PaletteBrightness.KeepOriginal));
        using var processor = new PaletteRemapProcessor(settings, new PaletteDetector());

        Assert.True(processor.TryApplySettingsJson("""{"tolerancePercent":5}"""));
        Assert.Equal(new PaletteRemapOptions(PaletteRemapOptions.DefaultColors, 5, PaletteBrightness.MatchNewColor), settings.Current);

        Assert.True(processor.TryApplySettingsJson("""{"colors":[]}"""));
        Assert.Empty(settings.Current.Colors);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{"tolerancePercent":-1}""")]
    [InlineData("""{"brightness":"Dazzling"}""")]
    [InlineData("""{"brightness":7}""")]
    [InlineData("""{"matchColorsIn":"Elsewhere"}""")]
    [InlineData("""{"matchColorsIn":7}""")]
    [InlineData("""{"sourcePalette":"Guess"}""")]
    [InlineData("""{"sourcePalette":7}""")]
    [InlineData("""{"colors":[null]}""")]
    [InlineData("""{"colors":[{"target":"#000000"}]}""")]
    [InlineData("""{"colors":[{"source":"red"}]}""")]
    [InlineData("""{"colors":[{"source":"#12345G"}]}""")]
    [InlineData("""{"colors":[{"source":12}]}""")]
    [InlineData("""{"colors":[{"source":"#000000","range":{"darkest":"#000000"}}]}""")]
    [InlineData("""{"colors":[{"source":"#000000","range":{"darkest":"#000000","lightest":"#111111","spreadPercent":-1}}]}""")]
    public void InvalidJson_IsRejected_LeavingSettingsUnchanged(string json)
    {
        var original = new PaletteRemapOptions([new(Blue, Red)], 8);
        var settings = new ProcessorSettings<PaletteRemapOptions>(original);
        using var processor = new PaletteRemapProcessor(settings, new PaletteDetector());

        Assert.False(processor.TryApplySettingsJson(json));

        Assert.Same(original, settings.Current);
    }

    [Fact]
    public void Options_CompareTheirColoursByValue_AndKeepTheirOwnCopy()
    {
        var colors = new List<PaletteEntry> { new(Red, Blue) };
        var options = new PaletteRemapOptions(colors);
        var same = new PaletteRemapOptions([new(Red, Blue)]);

        colors.Clear();

        Assert.Equal(same, options);
        Assert.Equal(same.GetHashCode(), options.GetHashCode());
        Assert.NotEqual(new PaletteRemapOptions([new(Red)]), options);
    }

    [Fact]
    public void OnlyIncoherentValuesAreRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PaletteRemapOptions(tolerancePercent: double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PaletteRemapOptions(tolerancePercent: -1));
        Assert.Equal(400, new PaletteRemapOptions(tolerancePercent: 400).TolerancePercent);
    }
}
