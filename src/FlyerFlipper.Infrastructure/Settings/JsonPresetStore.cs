using System.Diagnostics;
using System.Text.Json;
using FlyerFlipper.Core.Presets;
using FlyerFlipper.Core.Settings;

namespace FlyerFlipper.Infrastructure.Settings;

/// <summary>
/// Presets as indented JSON, one <c>&lt;name&gt;.json</c> file each, in a <c>presets</c> folder beside the settings
/// file (decision 32i). The folder is made on the first save.
/// </summary>
public sealed class JsonPresetStore : IPresetStore
{
    public const string Extension = ".json";

    public JsonPresetStore(string folderPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folderPath);
        FolderPath = Path.GetFullPath(folderPath);
    }

    public string FolderPath { get; }

    /// <summary>The presets folder for a settings file: <c>presets</c>, beside it.</summary>
    public static string FolderBeside(string settingsFilePath)
        => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(settingsFilePath))!, "presets");

    public IReadOnlyList<string> List()
    {
        try
        {
            return Directory.Exists(FolderPath)
                ? [.. Directory.EnumerateFiles(FolderPath, "*" + Extension)
                    .Select(Path.GetFileNameWithoutExtension)
                    .OfType<string>()
                    .Where(n => n.Length > 0)
                    .Order(StringComparer.CurrentCultureIgnoreCase)]
                : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.WriteLine($"Could not list presets in '{FolderPath}': {ex.Message}");
            return [];
        }
    }

    public IReadOnlyList<PipelineStepSettings> Load(string name)
    {
        var path = PathOf(name) ?? throw new PresetLoadException($"There is no preset named \"{PresetNames.Clean(name)}\".");
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            var preset = JsonSerializer.Deserialize(stream, AppSettingsJsonContext.Default.PresetFile);
            return preset?.Steps ?? throw new PresetLoadException($"The preset file {Path.GetFileName(path)} has no steps in it.");
        }
        catch (JsonException ex)
        {
            throw new PresetLoadException($"The preset file {Path.GetFileName(path)} is damaged ({ex.Message}).", ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            throw new PresetLoadException($"The preset file {Path.GetFileName(path)} could not be read: {ex.Message}", ex);
        }
    }

    public void Save(string name, IReadOnlyList<PipelineStepSettings> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        if (PresetNames.Problem(name) is { } problem)
        {
            throw new ArgumentException(problem, nameof(name));
        }

        Directory.CreateDirectory(FolderPath);
        var clean = PresetNames.Clean(name);
        var target = Path.Combine(FolderPath, clean + Extension);

        // Write beside the target, then swap in, so a crash mid-write never leaves a truncated preset.
        var temporaryPath = target + ".tmp";
        using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, new PresetFile { Steps = steps }, AppSettingsJsonContext.Default.PresetFile);
        }

        // Replacing "Mono" with "mono": on a case-sensitive file system the old file would stay beside the new one.
        if (PathOf(clean) is { } existing && !string.Equals(existing, target, StringComparison.Ordinal))
        {
            File.Delete(existing);
        }

        File.Move(temporaryPath, target, overwrite: true);
    }

    public void Delete(string name)
    {
        if (PathOf(name) is { } path)
        {
            File.Delete(path);
        }
    }

    /// <summary>The file of the preset whose name matches ignoring case, or null.</summary>
    private string? PathOf(string name)
    {
        var clean = PresetNames.Clean(name);
        if (PresetNames.Problem(clean) is not null || !Directory.Exists(FolderPath))
        {
            return null;
        }

        return Directory.EnumerateFiles(FolderPath, "*" + Extension)
            .FirstOrDefault(p => string.Equals(Path.GetFileNameWithoutExtension(p), clean, StringComparison.OrdinalIgnoreCase));
    }
}
