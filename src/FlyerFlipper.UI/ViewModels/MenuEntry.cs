using System.Windows.Input;

namespace FlyerFlipper.UI.ViewModels;

/// <summary>An item of a menu whose items aren't known until the app runs.</summary>
/// <param name="Header">
/// A string, where an underscore marks the access key, or a <see cref="PlainText"/> for a name that came from the user.
/// </param>
public sealed record MenuEntry(object Header, ICommand? Command = null, object? Parameter = null)
{
    /// <summary>A line between items: a menu shows one for this string.</summary>
    public static MenuEntry Separator { get; } = new("-");

    public bool IsEnabled { get; init; } = true;

    /// <summary>The submenu's items; empty for none.</summary>
    public IReadOnlyList<MenuEntry> Items { get; init; } = [];

    /// <summary>The name for screen readers.</summary>
    public string Name => Header is string text ? text.Replace("_", "", StringComparison.Ordinal) : Header.ToString()!;

    /// <summary>An item for something the user named, shown exactly as it is; the command gets the name.</summary>
    public static MenuEntry ForName(string name, ICommand command) => new(new PlainText(name), command, name);
}

/// <summary>Text to show as it is: an underscore is no access key, and "-" is no line.</summary>
public sealed record PlainText(string Text)
{
    public override string ToString() => Text;
}
