using System.Text.Json;
using FlyerFlipper.Core.Presets;
using FlyerFlipper.Core.Settings;
using FlyerFlipper.Infrastructure.Settings;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Settings;

public sealed class PresetStoreTests : IDisposable
{
    private readonly TempDirectory _temp = new();
    private readonly JsonPresetStore _store;

    public PresetStoreTests()
    {
        _store = new JsonPresetStore(Path.Combine(_temp.Path, "presets"));
    }

    public void Dispose() => _temp.Dispose();

    private static JsonElement Json(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static readonly PipelineStepSettings[] Steps =
    [
        new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "warp", true, Json("""{"amplitude":12}"""), "Ripple"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222222"), "invert", false, Json("{}")),
    ];

    [Fact]
    public void ThePresetsFolder_IsBesideTheSettingsFile()
        => Assert.Equal(Path.Combine(_temp.Path, "presets"), JsonPresetStore.FolderBeside(Path.Combine(_temp.Path, "settings.json")));

    [Fact]
    public void WithNoFolderYet_ThereAreNoPresets()
        => Assert.Empty(_store.List());

    [Fact]
    public void ASavedPreset_IsOneJsonFileNamedAfterIt_AndLoadsBackTheSameSteps()
    {
        _store.Save("Halftone flyers", Steps);

        var file = Path.Combine(_store.FolderPath, "Halftone flyers.json");
        Assert.True(File.Exists(file));
        using (var document = JsonDocument.Parse(File.ReadAllText(file)))
        {
            Assert.Equal(1, document.RootElement.GetProperty("version").GetInt32());
            Assert.Equal(2, document.RootElement.GetProperty("steps").GetArrayLength());
            Assert.False(document.RootElement.GetProperty("steps")[1].TryGetProperty("label", out _)); // no label: left out
        }

        var loaded = _store.Load("Halftone flyers");
        Assert.Equal(Steps.Select(s => (s.Id, s.Type, s.Enabled, s.Label)), loaded.Select(s => (s.Id, s.Type, s.Enabled, s.Label)));
        Assert.Equal(12, loaded[0].Options.GetProperty("amplitude").GetInt32());
    }

    [Fact]
    public void List_GivesTheNamesSorted_IgnoringOtherFiles()
    {
        _store.Save("beta", Steps);
        _store.Save("Alpha", Steps);
        File.WriteAllText(Path.Combine(_store.FolderPath, "notes.txt"), "not a preset");
        File.WriteAllText(Path.Combine(_store.FolderPath, "gamma.json.tmp"), "half written");

        Assert.Equal(["Alpha", "beta"], _store.List());
    }

    [Fact]
    public void SavingUnderTheSameNameInAnotherCase_ReplacesThePreset_LeavingOneFile()
    {
        _store.Save("Mono", Steps);

        _store.Save("MONO", Steps[..1]);

        Assert.Equal(["MONO"], _store.List());
        Assert.Single(_store.Load("mono"));
    }

    [Fact]
    public void Delete_RemovesThePresetsFile_AndADeletedOrMissingPreset_CantBeLoaded()
    {
        _store.Save("Mono", Steps);

        _store.Delete("mono");
        _store.Delete("never saved"); // nothing happens

        Assert.Empty(_store.List());
        Assert.Contains("no preset named", Assert.Throws<PresetLoadException>(() => _store.Load("Mono")).Message);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("""{"version":1}""")]
    [InlineData("null")]
    [InlineData("""{"steps":"warp"}""")]
    public void ADamagedFile_ReportsWhichFile_WhenLoaded(string contents)
    {
        Directory.CreateDirectory(_store.FolderPath);
        File.WriteAllText(Path.Combine(_store.FolderPath, "Broken.json"), contents);

        Assert.Equal(["Broken"], _store.List()); // still listed, so it can be deleted or replaced
        var error = Assert.Throws<PresetLoadException>(() => _store.Load("Broken"));
        Assert.Contains("Broken.json", error.Message);
    }

    [Fact]
    public void ANameThatCantBeAFileName_IsRefused()
        => Assert.Throws<ArgumentException>(() => _store.Save("a:b", Steps));
}

public class PresetNamesTests
{
    [Theory]
    [InlineData("Halftone flyers")]
    [InlineData("  padded  ")]
    [InlineData("v1.2 (final)")]
    [InlineData("CONsole")]
    [InlineData("under_score & ampersand")]
    public void Allowed(string name) => Assert.Null(PresetNames.Problem(name));

    [Theory]
    [InlineData(null, "Enter a name.")]
    [InlineData("   ", "Enter a name.")]
    [InlineData("a/b", "can't contain")]
    [InlineData("a\\b", "can't contain")]
    [InlineData("what?", "can't contain")]
    [InlineData("tab\there", "can't contain")]
    [InlineData("ends.", "end with a period")]
    [InlineData("con", "reserved")]
    [InlineData("LPT1.json", "reserved")]
    public void Refused(string? name, string reason) => Assert.Contains(reason, PresetNames.Problem(name));

    [Fact]
    public void ALongNameIsRefused()
    {
        Assert.Null(PresetNames.Problem(new string('a', PresetNames.MaxLength)));
        Assert.Contains("at most", PresetNames.Problem(new string('a', PresetNames.MaxLength + 1)));
    }
}
