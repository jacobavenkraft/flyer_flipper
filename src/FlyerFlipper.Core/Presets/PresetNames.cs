namespace FlyerFlipper.Core.Presets;

/// <summary>
/// What a preset may be called. A preset's name is its file name, so the rules are those of a file name on
/// Windows, applied everywhere, so a presets folder copied between machines keeps working.
/// </summary>
public static class PresetNames
{
    public const int MaxLength = 100;

    /// <summary>Shown in the error message; control characters are refused too.</summary>
    public const string ForbiddenCharacters = "\\ / : * ? \" < > |";

    private static readonly char[] Forbidden = ['\\', '/', ':', '*', '?', '"', '<', '>', '|'];

    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>The name as it will be used: without surrounding spaces.</summary>
    public static string Clean(string? name) => name?.Trim() ?? string.Empty;

    /// <summary>Why <paramref name="name"/> (once <see cref="Clean"/>ed) can't be used, or null if it can.</summary>
    public static string? Problem(string? name)
    {
        var clean = Clean(name);
        if (clean.Length == 0)
        {
            return "Enter a name.";
        }

        if (clean.Length > MaxLength)
        {
            return $"Use at most {MaxLength} characters.";
        }

        if (clean.IndexOfAny(Forbidden) >= 0 || clean.Any(char.IsControl))
        {
            return $"A name can't contain {ForbiddenCharacters}";
        }

        if (clean.EndsWith('.'))
        {
            return "A name can't end with a period.";
        }

        var stem = clean.Split('.')[0].TrimEnd();
        return Reserved.Contains(stem) ? $"\"{stem}\" is reserved by Windows; choose another name." : null;
    }
}
