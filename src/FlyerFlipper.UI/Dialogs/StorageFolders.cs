using Avalonia.Platform.Storage;

namespace FlyerFlipper.UI.Dialogs;

/// <summary>Folder helpers shared by the storage-provider pickers.</summary>
internal static class StorageFolders
{
    /// <summary>The folder at <paramref name="path"/>, or null when there is none to start in.</summary>
    public static async Task<IStorageFolder?> TryGetFolderAsync(IStorageProvider storage, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            return await storage.TryGetFolderFromPathAsync(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            // A saved folder that has since been deleted or become unreadable just means "no preference".
            return null;
        }
    }
}
