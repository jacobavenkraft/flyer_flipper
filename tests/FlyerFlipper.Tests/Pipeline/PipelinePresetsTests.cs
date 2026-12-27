using System.Text.Json;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Presets;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Settings;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Pipeline;

public class PipelinePresetsTests : IDisposable
{
    private readonly PipelineSteps _steps = new(BuiltInProcessorTypes.Create(), DefaultPipeline.TypeIds);
    private readonly InMemoryPresetStore _store = new();
    private readonly PipelinePresets _presets;
    private int _currentChanges;

    public PipelinePresetsTests()
    {
        _presets = new PipelinePresets(_steps, _store);
        _presets.CurrentChanged += (_, _) => _currentChanges++;
    }

    public void Dispose()
    {
        _presets.Dispose();
        _steps.Dispose();
    }

    private PipelineStep StepOf(string typeId) => _steps.Steps.First(s => s.TypeId == typeId);

    private static JsonElement Json(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    [Fact]
    public void NothingIsCurrent_AtFirst()
    {
        Assert.Null(_presets.CurrentName);
        Assert.False(_presets.IsModified);
    }

    [Fact]
    public void Save_StoresTheSteps_AndMakesThePresetCurrent_Unedited()
    {
        StepOf(ProcessorTypeIds.Warp).IsEnabled = true;
        StepOf(ProcessorTypeIds.Warp).Label = "Ripple";

        _presets.Save("  Wavy  ");

        Assert.Equal("Wavy", _presets.CurrentName); // trimmed
        Assert.False(_presets.IsModified);
        Assert.Equal(1, _currentChanges);
        var saved = _store.Presets["Wavy"];
        Assert.Equal(_steps.Steps.Select(s => s.TypeId), saved.Select(s => s.Type));
        Assert.Equal("Ripple", saved.Single(s => s.Type == ProcessorTypeIds.Warp).Label);
        Assert.True(saved.Single(s => s.Type == ProcessorTypeIds.Warp).Enabled);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a/b")]
    [InlineData("CON")]
    public void Save_RefusesANameThatCantBeAFileName(string name)
    {
        Assert.Throws<ArgumentException>(() => _presets.Save(name));
        Assert.Empty(_store.Presets);
        Assert.Null(_presets.CurrentName);
    }

    [Fact]
    public void EditingTheSteps_MarksThePresetEdited_AndUndoingTheEdit_ClearsTheMark()
    {
        _presets.Save("Base");

        StepOf(ProcessorTypeIds.Invert).IsEnabled = true;
        Assert.True(_presets.IsModified);

        StepOf(ProcessorTypeIds.Invert).IsEnabled = false;
        Assert.False(_presets.IsModified);
        Assert.Equal(3, _currentChanges); // saved, edited, back
    }

    [Theory]
    [InlineData("label")]
    [InlineData("options")]
    [InlineData("order")]
    [InlineData("added")]
    public void EveryKindOfEdit_CountsAsAnEdit(string edit)
    {
        _presets.Save("Base");

        switch (edit)
        {
            case "label": StepOf(ProcessorTypeIds.Flip).Label = "Mirror"; break;
            case "options": ((ProcessorSettings<ResizeOptions>)StepOf(ProcessorTypeIds.Resize).Instance!.Settings).Update(new ResizeOptions(123, 456)); break;
            case "order": _steps.Move(StepOf(ProcessorTypeIds.Resize).Id, 0); break;
            case "added": _steps.Add(ProcessorTypeIds.Warp, 0); break;
        }

        Assert.True(_presets.IsModified);
    }

    [Fact]
    public void DuplicatingAndRemovingAStep_GivesTheSameSteps_SoNotEdited_ThoughTheIdsDiffer()
    {
        _presets.Save("Base");
        var copy = _steps.Duplicate(StepOf(ProcessorTypeIds.Flip).Id)!;
        _steps.Remove(StepOf(ProcessorTypeIds.Flip).Id); // the original; the copy is named "Flip 2"
        copy.Label = null;

        Assert.False(_presets.IsModified);
    }

    [Fact]
    public void Load_ReplacesTheSteps_AtOnce_AndMakesThePresetCurrent()
    {
        StepOf(ProcessorTypeIds.Warp).IsEnabled = true;
        StepOf(ProcessorTypeIds.Warp).Label = "Ripple";
        _presets.Save("Wavy");
        _steps.Load([new PipelineStepSettings(Guid.NewGuid(), ProcessorTypeIds.Invert, true, default)]);
        Assert.True(_presets.IsModified);

        _presets.Load("wavy"); // any case

        Assert.Equal("Wavy", _presets.CurrentName); // as stored
        Assert.False(_presets.IsModified);
        Assert.Equal(7, _steps.Steps.Count);
        Assert.Equal("Ripple", StepOf(ProcessorTypeIds.Warp).DisplayName);
        Assert.True(StepOf(ProcessorTypeIds.Warp).IsEnabled);
    }

    [Fact]
    public void ADamagedPreset_IsNotLoaded_AndTheStepsAndCurrentPresetStayAsTheyWere()
    {
        _presets.Save("Good");
        StepOf(ProcessorTypeIds.Invert).IsEnabled = true;
        _store.Damaged.Add("Broken");
        var before = _steps.Steps.ToArray();

        var error = Assert.Throws<PresetLoadException>(() => _presets.Load("Broken"));

        Assert.Contains("damaged", error.Message);
        Assert.Equal(before, _steps.Steps);
        Assert.Equal("Good", _presets.CurrentName);
        Assert.True(_presets.IsModified);
    }

    [Fact]
    public void DeletingTheCurrentPreset_LeavesNoPresetCurrent_ButDeletingAnother_DoesNot()
    {
        _presets.Save("Other");
        _presets.Save("Mine");

        _presets.Delete("Other");
        Assert.Equal("Mine", _presets.CurrentName);

        _presets.Delete("MINE");
        Assert.Null(_presets.CurrentName);
        Assert.False(_presets.IsModified);
        Assert.Empty(_store.Presets);
    }

    [Fact]
    public void Find_MatchesIgnoringCase_AndGivesTheStoredName()
    {
        _presets.Save("Mono Poster");

        Assert.Equal("Mono Poster", _presets.Find(" mono poster "));
        Assert.Null(_presets.Find("Mono"));
    }

    [Fact]
    public void Restore_ComparesTheStepsWithThePresetsFile()
    {
        _presets.Save("Base");
        using var restarted = new PipelinePresets(_steps, _store);

        restarted.Restore("Base");
        Assert.Equal("Base", restarted.CurrentName);
        Assert.False(restarted.IsModified);

        StepOf(ProcessorTypeIds.Grayscale).IsEnabled = true;
        using var restartedEdited = new PipelinePresets(_steps, _store);
        restartedEdited.Restore("Base");
        Assert.True(restartedEdited.IsModified);
    }

    [Fact]
    public void Restore_ComparesWithTheStepsAsLoaded_SoAFileThatLeavesOptionsOut_IsNotAnEdit()
    {
        // A hand-written preset: Resize with no options at all, which load as Resize's defaults.
        _store.Presets["Sparse"] = [new PipelineStepSettings(Guid.NewGuid(), ProcessorTypeIds.Resize, true, Json("{}"))];
        _presets.Load("Sparse");

        using var restarted = new PipelinePresets(_steps, _store);
        restarted.Restore("Sparse");

        Assert.False(restarted.IsModified);
    }

    [Fact]
    public void APresetWrittenWithDerivedValues_IsNotAnEdit_OnLoadOrAfterARestart()
    {
        // Older versions saved computed values (hasEffect, swapsDimensions) in each step's options; they are no longer written.
        _store.Presets["Turned"] =
        [
            new PipelineStepSettings(Guid.NewGuid(), ProcessorTypeIds.Rotate, true, Json("""{"angle":"Clockwise90","hasEffect":true,"swapsDimensions":true}""")),
            new PipelineStepSettings(Guid.NewGuid(), ProcessorTypeIds.ChannelMap, true, Json("""{"red":"Blue","green":"Green","blue":"Red","hasEffect":true}""")),
            new PipelineStepSettings(Guid.NewGuid(), ProcessorTypeIds.Warp, true, Json("""{"intensityDegrees":90,"hasEffect":true}""")),
        ];

        _presets.Load("Turned");
        Assert.False(_presets.IsModified);

        using var restarted = new PipelinePresets(_steps, _store);
        restarted.Restore("Turned");
        Assert.False(restarted.IsModified);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Gone")]
    [InlineData("Broken")]
    public void Restore_OfNothing_OrOfAPresetThatIsGoneOrDamaged_LeavesNoPresetCurrent(string? name)
    {
        _store.Damaged.Add("Broken");

        _presets.Restore(name);

        Assert.Null(_presets.CurrentName);
        Assert.False(_presets.IsModified);
    }

    [Fact]
    public void Normalize_GivesTheStepsAsTheyWouldLoad_WithoutChangingTheCurrentSteps()
    {
        var before = _steps.Steps.ToArray();

        var normalized = _steps.Normalize([new PipelineStepSettings(Guid.NewGuid(), ProcessorTypeIds.Resize, true, Json("{}"))]);

        Assert.Equal(before, _steps.Steps);
        var options = Assert.Single(normalized).Options;
        Assert.True(options.TryGetProperty("maxWidth", out _)); // filled in by the processor
    }
}
