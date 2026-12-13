using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.Tests.TestSupport;

/// <summary>A name dialog that answers from a queue (null: the user cancelled) and records the names it was opened with.</summary>
internal sealed class StubPresetNameDialog : IPresetNameDialog
{
    public Queue<string?> Answers { get; } = new();

    public List<string> Asked { get; } = [];

    public Task<string?> AskAsync(string initialName)
    {
        Asked.Add(initialName);
        return Task.FromResult(Answers.Count > 0 ? Answers.Dequeue() : null);
    }
}
