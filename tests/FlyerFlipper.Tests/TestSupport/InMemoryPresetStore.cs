using FlyerFlipper.Core.Presets;
using FlyerFlipper.Core.Settings;

namespace FlyerFlipper.Tests.TestSupport;

/// <summary>Presets kept in memory, named ignoring case like the real store. Names in <see cref="Damaged"/> fail to load.</summary>
internal sealed class InMemoryPresetStore : IPresetStore
{
    public Dictionary<string, IReadOnlyList<PipelineStepSettings>> Presets { get; } = new(StringComparer.OrdinalIgnoreCase);

    public HashSet<string> Damaged { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>When set, saving and deleting throw it.</summary>
    public Exception? WriteFailure { get; set; }

    public IReadOnlyList<string> List() => [.. Presets.Keys.Union(Damaged, StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)];

    public IReadOnlyList<PipelineStepSettings> Load(string name)
    {
        if (Damaged.Contains(name))
        {
            throw new PresetLoadException($"The preset file {name}.json is damaged.");
        }

        return Presets.TryGetValue(name, out var steps) ? steps : throw new PresetLoadException($"There is no preset named \"{name}\".");
    }

    public void Save(string name, IReadOnlyList<PipelineStepSettings> steps)
    {
        if (WriteFailure is not null)
        {
            throw WriteFailure;
        }

        Presets.Remove(name);
        Damaged.Remove(name);
        Presets[name] = steps;
    }

    public void Delete(string name)
    {
        if (WriteFailure is not null)
        {
            throw WriteFailure;
        }

        Presets.Remove(name);
        Damaged.Remove(name);
    }
}
