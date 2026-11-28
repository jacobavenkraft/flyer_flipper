using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace FlyerFlipper.UI.Dialogs;

/// <summary>What the storage-provider dialogs share.</summary>
/// <remarks>
/// The window is found at call time rather than injected, because the dialogs are registered before any
/// window exists. Same approach as <c>AvaloniaApplicationShutdown</c>.
/// </remarks>
internal static class StorageLocations
{
    public static Window? MainWindow()
        => (Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

    public static TopLevel? MainTopLevel() => TopLevel.GetTopLevel(MainWindow());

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
