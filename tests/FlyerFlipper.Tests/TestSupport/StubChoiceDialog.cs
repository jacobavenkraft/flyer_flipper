using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.Tests.TestSupport;

/// <summary>A choice dialog that answers with a canned choice and records what it was asked.</summary>
internal sealed class StubChoiceDialog : IChoiceDialog
{
    /// <summary>The label to answer with; null means the user dismissed the dialog (cancel).</summary>
    public string? NextAnswer { get; set; }

    public List<ChoiceRequest> Requests { get; } = [];

    public Task<int> ShowAsync(ChoiceRequest request)
    {
        Requests.Add(request);
        var index = NextAnswer is null ? -1 : request.Choices.ToList().IndexOf(NextAnswer);
        return Task.FromResult(index < 0 ? request.CancelIndex : index);
    }
}
