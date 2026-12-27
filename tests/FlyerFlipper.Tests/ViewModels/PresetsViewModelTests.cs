using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Presets;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Imaging.Processors;
using FlyerFlipper.Tests.TestSupport;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.Tests.ViewModels;

public sealed class PresetsViewModelTests : IDisposable
{
    private sealed class RecordingStatus : IStatusMessages
    {
        public List<string> Errors { get; } = [];

        public void ShowError(string message) => Errors.Add(message);
    }

    private readonly PipelineSteps _steps = new(BuiltInProcessorTypes.Create(), DefaultPipeline.TypeIds);
    private readonly InMemoryPresetStore _store = new();
    private readonly PipelinePresets _presets;
    private readonly StubPresetNameDialog _names = new();
    private readonly StubChoiceDialog _choices = new();
    private readonly RecordingStatus _status = new();
    private readonly PresetsViewModel _vm;

    public PresetsViewModelTests()
    {
        _presets = new PipelinePresets(_steps, _store);
        _vm = new PresetsViewModel(_presets, _names, _choices, _status);
    }

    public void Dispose()
    {
        _vm.Dispose();
        _presets.Dispose();
        _steps.Dispose();
    }

    private PipelineStep StepOf(string typeId) => _steps.Steps.First(s => s.TypeId == typeId);

    [Fact]
    public async Task TheButton_SaysPresets_ThenThePresetsName_WithAStarOnceEdited()
    {
        var changed = new List<string?>();
        _vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        Assert.Equal("Presets", _vm.ButtonText);

        _names.Answers.Enqueue("Mono");
        await _vm.SaveAsCommand.ExecuteAsync(null);
        Assert.Equal("Mono", _vm.ButtonText);
        Assert.False(_vm.CanSaveCurrent);

        StepOf(ProcessorTypeIds.Grayscale).IsEnabled = true;
        Assert.Equal("Mono*", _vm.ButtonText);
        Assert.True(_vm.CanSaveCurrent);
        Assert.Equal("Save \"Mono\"", _vm.SaveCurrentText);
        Assert.Contains(nameof(PresetsViewModel.ButtonText), changed);
    }

    [Fact]
    public async Task SaveAs_StartsFromTheCurrentPresetsName()
    {
        _presets.Save("Mono");

        await _vm.SaveAsCommand.ExecuteAsync(null); // cancelled

        Assert.Equal(["Mono"], _names.Asked);
        Assert.Equal(["Mono"], _store.Presets.Keys);
    }

    [Fact]
    public async Task SaveAs_UnderATakenName_AsksToReplace_AndCancelGoesBackToTheName_ThenReplaceSaves()
    {
        _store.Save("Mono", []); // an empty preset, not current
        _choices.NextAnswer = "Cancel";
        _names.Answers.Enqueue("mono ");

        await _vm.SaveAsCommand.ExecuteAsync(null); // Cancel: back to the dialog, on the name typed; then cancelled there

        Assert.Equal(["", "mono"], _names.Asked);
        Assert.Equal("A preset named \"Mono\" already exists. Replace it?", Assert.Single(_choices.Requests).Message);
        Assert.Empty(_store.Presets["Mono"]);

        _choices.NextAnswer = "Replace";
        _names.Answers.Enqueue("mono");
        await _vm.SaveAsCommand.ExecuteAsync(null);

        Assert.Equal(7, _store.Presets["mono"].Count);
        Assert.Equal("mono", _vm.ButtonText);
    }

    [Fact]
    public async Task CancellingTheNameDialog_SavesNothing()
    {
        await _vm.SaveAsCommand.ExecuteAsync(null);

        Assert.Empty(_store.Presets);
        Assert.Empty(_choices.Requests);
    }

    [Fact]
    public void SaveCurrent_UpdatesTheLoadedPreset_WithoutAsking()
    {
        _presets.Save("Mono");
        StepOf(ProcessorTypeIds.Grayscale).IsEnabled = true;

        _vm.SaveCurrentCommand.Execute(null);

        Assert.Empty(_choices.Requests);
        Assert.Equal("Mono", _vm.ButtonText);
        Assert.True(_store.Presets["Mono"].Single(s => s.Type == ProcessorTypeIds.Grayscale).Enabled);
    }

    [Fact]
    public void Load_ReplacesTheSteps_AtOnce()
    {
        StepOf(ProcessorTypeIds.Grayscale).IsEnabled = true;
        _presets.Save("Gray");
        _steps.Load([]);

        _vm.LoadCommand.Execute("Gray");

        Assert.Empty(_choices.Requests);
        Assert.Equal(7, _steps.Steps.Count);
        Assert.True(StepOf(ProcessorTypeIds.Grayscale).IsEnabled);
        Assert.Equal("Gray", _vm.ButtonText);
    }

    [Fact]
    public void LoadingADamagedPreset_IsReportedInTheStatusBubble_AndChangesNothing()
    {
        _store.Damaged.Add("Broken");
        var before = _steps.Steps.ToArray();

        _vm.LoadCommand.Execute("Broken");

        Assert.Equal(before, _steps.Steps);
        Assert.Equal("Presets", _vm.ButtonText);
        Assert.StartsWith("Could not load preset \"Broken\": ", Assert.Single(_status.Errors));
    }

    [Fact]
    public async Task Delete_AsksFirst()
    {
        _presets.Save("Mono");

        _choices.NextAnswer = "Cancel";
        await _vm.DeleteCommand.ExecuteAsync("Mono");
        Assert.Equal("Delete the preset \"Mono\"? This can't be undone.", Assert.Single(_choices.Requests).Message);
        Assert.Contains("Mono", _store.Presets.Keys);

        _choices.NextAnswer = "Delete";
        await _vm.DeleteCommand.ExecuteAsync("Mono");
        Assert.Empty(_store.Presets);
        Assert.Equal("Presets", _vm.ButtonText);
        Assert.Empty(_vm.Names);
    }

    [Fact]
    public async Task AFailedSaveOrDelete_IsReported()
    {
        _store.WriteFailure = new IOException("Disk full.");
        _names.Answers.Enqueue("Mono");

        await _vm.SaveAsCommand.ExecuteAsync(null);
        _choices.NextAnswer = "Delete";
        await _vm.DeleteCommand.ExecuteAsync("Other");

        Assert.Equal(["Could not save preset \"Mono\": Disk full.", "Could not delete preset \"Other\": Disk full."], _status.Errors);
        Assert.Equal("Presets", _vm.ButtonText);
    }

    [Fact]
    public void Refresh_ReadsTheSavedNames()
    {
        _store.Save("b", []);
        _store.Save("A", []);

        _vm.Refresh();

        Assert.Equal(["A", "b"], _vm.Names);
    }
}
