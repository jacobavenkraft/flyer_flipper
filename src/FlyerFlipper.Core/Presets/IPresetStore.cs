using FlyerFlipper.Core.Settings;

namespace FlyerFlipper.Core.Presets;

/// <summary>
/// Named presets (decision 32i): saved pipelines, one file per preset. Names are matched ignoring case, so
/// "Mono" and "mono" are the same preset on every platform.
/// </summary>
public interface IPresetStore
{
    /// <summary>The saved presets' names, sorted. Empty when there are none (or no presets folder yet).</summary>
    IReadOnlyList<string> List();

    /// <summary>The steps saved in preset <paramref name="name"/>.</summary>
    /// <exception cref="PresetLoadException">There is no such preset, or its file is unreadable or damaged.</exception>
    IReadOnlyList<PipelineStepSettings> Load(string name);

    /// <summary>
    /// Saves <paramref name="steps"/> as preset <paramref name="name"/>, replacing any preset of that name (in any
    /// case) atomically.
    /// </summary>
    /// <exception cref="IOException">The preset could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The preset could not be written.</exception>
    void Save(string name, IReadOnlyList<PipelineStepSettings> steps);

    /// <summary>Deletes preset <paramref name="name"/>; nothing happens if there is none.</summary>
    /// <exception cref="IOException">The preset could not be deleted.</exception>
    /// <exception cref="UnauthorizedAccessException">The preset could not be deleted.</exception>
    void Delete(string name);
}

/// <summary>A preset could not be loaded; the message says why, for the user.</summary>
public sealed class PresetLoadException : Exception
{
    public PresetLoadException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
