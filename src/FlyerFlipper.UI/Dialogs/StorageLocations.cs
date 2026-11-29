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

    /// <summary>
    /// The window a new dialog belongs to: the most recently opened one still showing, which is the
    /// Export dialog while that is open, else the main window. A dialog owned by a window hidden behind
    /// a modal one would open underneath it.
    /// </summary>
    public static Window? TopWindow()
    {
        var desktop = Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        return desktop?.Windows.LastOrDefault(w => w.IsVisible) ?? desktop?.MainWindow;
    }

    public static TopLevel? TopLevelForDialogs() => TopLevel.GetTopLevel(TopWindow());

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
