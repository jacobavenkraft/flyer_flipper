using FlyerFlipper.Core.Source;

namespace FlyerFlipper.Core.Viewport;

public sealed class ViewportModeService : IViewportModeService, IDisposable
{
    private readonly IImageCatalog _catalog;

    /// <summary>The current image's path, kept so it can be found again in a reloaded set.</summary>
    private string? _currentPath;

    public ViewportModeService(IImageCatalog catalog)
    {
        _catalog = catalog;
        CurrentIndex = catalog.Images.Count > 0 ? 0 : -1;
        _currentPath = CurrentImage?.FullPath;
        _catalog.ImagesChanged += OnImagesChanged;
    }

    public ViewportMode Mode { get; private set; } = ViewportMode.Grid;

    public int CurrentIndex { get; private set; }

    public ImageReference? CurrentImage => CurrentIndex >= 0 ? _catalog.Images[CurrentIndex] : null;

    public int ImageCount => _catalog.Images.Count;

    public bool CanMovePrevious => CurrentIndex > 0;

    public bool CanMoveNext => CurrentIndex >= 0 && CurrentIndex < ImageCount - 1;

    public ViewportScaleMode ScaleMode { get; private set; } = ViewportScaleMode.FitToWindow;

    public event EventHandler<ViewportMode>? ModeChanged;

    public event EventHandler<ViewportScaleMode>? ScaleModeChanged;

    public void SetScaleMode(ViewportScaleMode scaleMode)
    {
        if (!Enum.IsDefined(scaleMode))
        {
            throw new ArgumentOutOfRangeException(nameof(scaleMode), scaleMode, null);
        }

        if (ScaleMode == scaleMode)
        {
            return;
        }

        ScaleMode = scaleMode;
        ScaleModeChanged?.Invoke(this, scaleMode);
    }

    public event EventHandler? CurrentImageChanged;

    public void ShowGrid() => SetMode(ViewportMode.Grid);

    public void Select(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, ImageCount);
        SetCurrentIndex(index);
    }

    public bool ShowSingle(int? index = null)
    {
        if (index is { } requested)
        {
            Select(requested);
        }

        if (CurrentIndex < 0)
        {
            return false;
        }

        SetMode(ViewportMode.Single);
        return true;
    }

    public bool ToggleMode()
    {
        if (Mode == ViewportMode.Single)
        {
            ShowGrid();
            return true;
        }

        return ShowSingle();
    }

    public bool MovePrevious()
    {
        if (!CanMovePrevious)
        {
            return false;
        }

        SetCurrentIndex(CurrentIndex - 1);
        return true;
    }

    public bool MoveNext()
    {
        if (!CanMoveNext)
        {
            return false;
        }

        SetCurrentIndex(CurrentIndex + 1);
        return true;
    }

    private void OnImagesChanged(object? sender, EventArgs e)
    {
        // The current image stays current when the new set still has it (decision 29e) — a filter change or a
        // reload of the same folder. Otherwise the set starts at its first image; an empty one can only be
        // shown as the (empty) grid.
        var kept = _currentPath is { } path ? IndexOfPath(path) : -1;
        CurrentIndex = kept >= 0 ? kept : ImageCount > 0 ? 0 : -1;
        _currentPath = CurrentImage?.FullPath;
        if (CurrentIndex < 0)
        {
            SetMode(ViewportMode.Grid);
        }

        CurrentImageChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SetCurrentIndex(int index)
    {
        if (CurrentIndex == index)
        {
            return;
        }

        CurrentIndex = index;
        _currentPath = CurrentImage?.FullPath;
        CurrentImageChanged?.Invoke(this, EventArgs.Empty);
    }

    private int IndexOfPath(string fullPath)
    {
        var images = _catalog.Images;
        for (var i = 0; i < images.Count; i++)
        {
            if (string.Equals(images[i].FullPath, fullPath, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    private void SetMode(ViewportMode mode)
    {
        if (Mode == mode)
        {
            return;
        }

        Mode = mode;
        ModeChanged?.Invoke(this, mode);
    }

    public void Dispose()
    {
        _catalog.ImagesChanged -= OnImagesChanged;
    }
}
