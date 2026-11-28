namespace FlyerFlipper.UI.Dialogs;

/// <summary>A question with a fixed set of answers, shown as one button each.</summary>
/// <param name="Title">Shown at the top of the dialog.</param>
/// <param name="Message">The question.</param>
/// <param name="Choices">Button labels, in order. The first is the default (Enter).</param>
/// <param name="CancelIndex">The answer given by Escape or by closing the dialog without choosing.</param>
public sealed record ChoiceRequest(string Title, string Message, IReadOnlyList<string> Choices, int CancelIndex)
{
    public IReadOnlyList<string> Choices { get; } = Validate(Choices, CancelIndex);

    private static IReadOnlyList<string> Validate(IReadOnlyList<string> choices, int cancelIndex)
    {
        ArgumentNullException.ThrowIfNull(choices);
        ArgumentOutOfRangeException.ThrowIfZero(choices.Count, nameof(choices));
        ArgumentOutOfRangeException.ThrowIfNegative(cancelIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(cancelIndex, choices.Count);
        return choices;
    }
}

/// <summary>
/// Asks the user to pick one of a few answers, modally over the main window. Used to confirm replacing
/// a file (Slice 14a), and meant for the export's "files already exist" question too (Slice 14b).
/// </summary>
/// <remarks>An interface so view models can be tested without a window.</remarks>
public interface IChoiceDialog
{
    /// <summary>Returns the index of the chosen answer, or <see cref="ChoiceRequest.CancelIndex"/>.</summary>
    Task<int> ShowAsync(ChoiceRequest request);
}
