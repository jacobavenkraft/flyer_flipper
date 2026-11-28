using FlyerFlipper.Core.Export;
using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.Tests.TestSupport;

/// <summary>A save dialog that returns canned answers and records what it was asked.</summary>
internal sealed class StubSaveFilePicker : ISaveFilePicker
{
    /// <summary>Answers for successive picks, used before <see cref="NextPath"/>. A null entry is a cancel.</summary>
    public Queue<SaveFileResult?> Answers { get; } = new();

    /// <summary>The path a pick returns once <see cref="Answers"/> is empty. Null means the user cancelled.</summary>
    public string? NextPath { get; set; }

    /// <summary>The file type that answer reports as selected; null for a dialog that reports none.</summary>
    public ImageFileFormat? NextSelectedFormat { get; set; }

    public List<SaveFileRequest> Requests { get; } = [];

    public int Calls => Requests.Count;

    public SaveFileRequest? LastRequest => Requests.Count == 0 ? null : Requests[^1];

    public Task<SaveFileResult?> PickSaveFileAsync(SaveFileRequest request)
    {
        Requests.Add(request);
        if (Answers.TryDequeue(out var queued))
        {
            return Task.FromResult(queued);
        }

        return Task.FromResult(NextPath is null ? null : new SaveFileResult(NextPath, NextSelectedFormat));
    }
}
