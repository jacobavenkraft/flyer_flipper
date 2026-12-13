using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.Core.Presets;
using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.UI.ViewModels;

/// <summary>
/// The Presets button on the steps' heading (decision 32i). Its menu: Save "current" (when the current preset has
/// been edited), Save as…, the saved presets (click to load, at once), and Delete (asks first). The button shows the
/// current preset's name, with a * once the steps differ from it. A preset that can't be loaded is reported in the
/// status bubble, and the steps stay as they were.
/// </summary>
public sealed partial class PresetsViewModel : ObservableObject, IDisposable
{
    public const string NoPresetText = "Presets";

    private readonly PipelinePresets _presets;
    private readonly IPresetNameDialog _nameDialog;
    private readonly IChoiceDialog _choices;
    private readonly IStatusMessages _status;

    public PresetsViewModel(PipelinePresets presets, IPresetNameDialog nameDialog, IChoiceDialog choices, IStatusMessages status)
    {
        _presets = presets;
        _nameDialog = nameDialog;
        _choices = choices;
        _status = status;
        _presets.CurrentChanged += OnCurrentChanged;
    }

    /// <summary>"Presets"; or the current preset's name, with a * once the steps differ from it.</summary>
    public string ButtonText => _presets.CurrentName is { } name ? (_presets.IsModified ? name + "*" : name) : NoPresetText;

    /// <summary>The menu's quick save: shown only when a current preset has been edited.</summary>
    public bool CanSaveCurrent => _presets.CurrentName is not null && _presets.IsModified;

    /// <summary>The quick save's menu text.</summary>
    public string SaveCurrentText => $"Save \"{_presets.CurrentName}\"";

    /// <summary>The saved presets, as of the last <see cref="Refresh"/> (each time the menu opens).</summary>
    [ObservableProperty]
    private IReadOnlyList<string> _names = [];

    /// <summary>Reads the presets folder again, so presets added or removed outside the app show up.</summary>
    public void Refresh()
    {
        var names = _presets.Names();
        if (!names.SequenceEqual(Names, StringComparer.Ordinal))
        {
            Names = names;
        }
    }

    /// <summary>Saves the steps over the current preset, without asking: it's the one being updated.</summary>
    [RelayCommand]
    private void SaveCurrent()
    {
        if (_presets.CurrentName is { } name)
        {
            TrySave(name);
        }
    }

    /// <summary>
    /// Asks for a name and saves the steps under it. A name already in use asks to replace that preset; declining
    /// goes back to the name, so cancelling the name dialog is the only way out.
    /// </summary>
    [RelayCommand]
    private async Task SaveAsAsync()
    {
        var name = _presets.CurrentName ?? string.Empty;
        while (true)
        {
            if (await _nameDialog.AskAsync(name) is not { } typed || PresetNames.Problem(typed) is not null)
            {
                return;
            }

            name = PresetNames.Clean(typed);
            if (_presets.Find(name) is not { } existing || await ConfirmReplaceAsync(existing))
            {
                TrySave(name);
                return;
            }
        }
    }

    /// <summary>Replaces the steps with the preset's, at once (decision 32i).</summary>
    [RelayCommand]
    private void Load(string name)
    {
        try
        {
            _presets.Load(name);
        }
        catch (PresetLoadException ex)
        {
            _status.ShowError($"Could not load preset \"{name}\": {ex.Message}");
        }
    }

    /// <summary>Deletes the preset once the user agrees.</summary>
    [RelayCommand]
    private async Task DeleteAsync(string name)
    {
        const int delete = 0;
        const int cancel = 1;
        var choice = await _choices.ShowAsync(new ChoiceRequest(
            "Delete preset?",
            $"Delete the preset \"{name}\"? This can't be undone.",
            ["Delete", "Cancel"],
            CancelIndex: cancel));
        if (choice != delete)
        {
            return;
        }

        try
        {
            _presets.Delete(name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _status.ShowError($"Could not delete preset \"{name}\": {ex.Message}");
        }

        Refresh();
    }

    private async Task<bool> ConfirmReplaceAsync(string existing)
    {
        const int replace = 0;
        const int cancel = 1;
        var choice = await _choices.ShowAsync(new ChoiceRequest(
            "Replace preset?",
            $"A preset named \"{existing}\" already exists. Replace it?",
            ["Replace", "Cancel"],
            CancelIndex: cancel));
        return choice == replace;
    }

    private void TrySave(string name)
    {
        try
        {
            _presets.Save(name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _status.ShowError($"Could not save preset \"{name}\": {ex.Message}");
        }

        Refresh();
    }

    private void OnCurrentChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(ButtonText));
        OnPropertyChanged(nameof(CanSaveCurrent));
        OnPropertyChanged(nameof(SaveCurrentText));
    }

    public void Dispose() => _presets.CurrentChanged -= OnCurrentChanged;
}
