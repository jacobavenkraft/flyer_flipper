using FlyerFlipper.Core.Export;

namespace FlyerFlipper.UI.Dialogs;

/// <summary>What to offer in a save dialog for an image.</summary>
/// <param name="SuggestedFileName">File name pre-filled in the dialog.</param>
/// <param name="StartIn">Folder to open at, if it still exists. Ignored when null or missing.</param>
/// <param name="DefaultFormat">The file type selected when the dialog opens.</param>
public sealed record SaveFileRequest(string SuggestedFileName, string? StartIn, ImageFileFormat DefaultFormat);

/// <summary>The user's answer to a save dialog.</summary>
/// <param name="Path">The chosen local path, exactly as the dialog returned it.</param>
/// <param name="SelectedFormat">
/// The file type selected in the dialog, or null when the dialog does not report one. It can disagree
/// with <paramref name="Path"/>'s extension — see <see cref="SaveFileNameRules"/>.
/// </param>
public sealed record SaveFileResult(string Path, ImageFileFormat? SelectedFormat);

/// <summary>
/// Asks the user where to save a file, using whatever dialog the platform provides. It does not confirm
/// overwriting: the caller does, once it knows the final name (decision 28f).
/// </summary>
/// <remarks>An interface so the view model can be tested without a window, like <see cref="IFolderPicker"/>.</remarks>
public interface ISaveFilePicker
{
    /// <summary>
    /// Shows the dialog and returns the user's answer, or <see langword="null"/> if they cancelled or no
    /// local path could be resolved.
    /// </summary>
    Task<SaveFileResult?> PickSaveFileAsync(SaveFileRequest request);
}
