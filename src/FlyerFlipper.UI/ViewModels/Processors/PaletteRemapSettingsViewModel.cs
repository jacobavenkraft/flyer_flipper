using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Core.Processors;

namespace FlyerFlipper.UI.ViewModels.Processors;

/// <summary>One row of the palette: a colour of the image and what it becomes.</summary>
public sealed partial class PaletteEntryViewModel : ObservableObject
{
    [ObservableProperty]
    private Color _source;

    /// <summary>The new colour. Remembered, and saved, while <see cref="IsUnchanged"/> is on, so turning it off brings it back.</summary>
    [ObservableProperty]
    private Color _target;

    /// <summary>True to leave this colour as it is.</summary>
    [ObservableProperty]
    private bool _isUnchanged;

    /// <summary>The shades a scan found, or null. A range belongs to the colour it was found with.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RangeBrush))]
    private PaletteRange? _range;

    public PaletteEntryViewModel(PaletteEntry entry)
    {
        _source = ToColor(entry.Source);
        _target = ToColor(entry.Target ?? entry.Source);
        _isUnchanged = entry.Keep;
        _range = entry.Range;
    }

    /// <summary>From the darkest shade found to the lightest, or null.</summary>
    public IBrush? RangeBrush => Range is null ? null : new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(ToColor(Range.Darkest), 0),
            new GradientStop(Source, 0.5),
            new GradientStop(ToColor(Range.Lightest), 1),
        },
    };

    partial void OnSourceChanged(Color value) => Range = null;

    // A kept colour whose new colour is still its own has none picked.
    public PaletteEntry ToEntry() => new(ToRgb(Source), IsUnchanged && Target == Source ? null : ToRgb(Target), IsUnchanged, Range);

    private static Color ToColor(RgbColor color) => Color.FromRgb(color.R, color.G, color.B);

    private static RgbColor ToRgb(Color color) => new(color.R, color.G, color.B);
}

public sealed partial class PaletteRemapSettingsViewModel : ObservableObject, IDisposable
{
    /// <summary>
    /// How long a colour has to rest before it is applied. A picker reports every step of a drag, and each
    /// applied change renders the images again.
    /// </summary>
    private static readonly TimeSpan ColorRest = TimeSpan.FromMilliseconds(200);

    private readonly ProcessorSettings<PaletteRemapOptions> _settings;
    private readonly ICurrentImagePalette _currentImage;
    private readonly IFolderPalette _folder;
    private readonly IPaletteDetector _detector;
    private readonly DispatcherTimer _colorTimer;
    private readonly CancellationTokenSource _disposed = new();
    private bool _applying;

    [ObservableProperty]
    private double _tolerancePercent;

    [ObservableProperty]
    private PaletteBrightness _brightness;

    [ObservableProperty]
    private PaletteMatching _matchColorsIn;

    [ObservableProperty]
    private PaletteSource _sourcePalette;

    /// <summary>Why the last detection gave nothing, or null.</summary>
    [ObservableProperty]
    private string? _detectError;

    /// <summary>How far a scan is, or how the last one went; null when there is nothing to say.</summary>
    [ObservableProperty]
    private string? _scanStatus;

    public PaletteRemapSettingsViewModel(
        ProcessorSettings<PaletteRemapOptions> settings, ICurrentImagePalette currentImage, IFolderPalette folder, IPaletteDetector detector)
    {
        _settings = settings;
        _currentImage = currentImage;
        _folder = folder;
        _detector = detector;
        _colorTimer = new DispatcherTimer { Interval = ColorRest };
        _colorTimer.Tick += OnColorRested;
        var current = settings.Current;
        _tolerancePercent = current.TolerancePercent;
        _brightness = current.Brightness;
        _matchColorsIn = current.MatchColorsIn;
        _sourcePalette = current.SourcePalette;
        ShowColors(current.Colors);
        _settings.Changed += OnSettingsChanged;
        _currentImage.ImageChanged += OnCurrentImageChanged;
        _folder.ImagesChanged += OnFolderImagesChanged;
    }

    public ObservableCollection<PaletteEntryViewModel> Colors { get; } = [];

    // Spinner span only; the options accept anything from 0 up.
    public double ToleranceMinimum => 0;

    public double ToleranceMaximum => 100;

    public bool IsMatchNewColor => Brightness == PaletteBrightness.MatchNewColor;

    public bool IsKeepOriginal => Brightness == PaletteBrightness.KeepOriginal;

    public bool IsMatchOriginalImage => MatchColorsIn == PaletteMatching.OriginalImage;

    public bool IsMatchImageSoFar => MatchColorsIn == PaletteMatching.ImageSoFar;

    public bool IsFixedPalette => SourcePalette == PaletteSource.Fixed;

    public bool IsAdjustPerImage => SourcePalette == PaletteSource.AdjustPerImage;

    public bool IsAverageOfImages => SourcePalette == PaletteSource.AverageOfImages;

    [RelayCommand]
    private void SetSourcePalette(PaletteSource source) => SourcePalette = source;

    private bool CanDetect() => _currentImage.HasImage;

    /// <summary>
    /// Replaces the source colours with the current image's main colours. A row whose colour is still there keeps its new
    /// colour and its Keep; one whose colour isn't is removed. Newly found colours change nothing until one is picked.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanDetect))]
    private async Task DetectAsync()
    {
        DetectError = null;
        IReadOnlyList<RgbColor> detected;
        try
        {
            detected = await _currentImage.DetectAsync(_settings, MatchColorsIn, _disposed.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (PaletteDetectionException ex)
        {
            DetectError = ex.Message;
            return;
        }

        if (_disposed.IsCancellationRequested)
        {
            return;
        }

        if (detected.Count == 0)
        {
            DetectError = "No colours found in this image.";
            return;
        }

        ReplaceSources(detected, static _ => null);
    }

    private bool CanScan() => _folder.HasImages;

    /// <summary>
    /// Replaces the source colours with the averages of all loaded images, each with its range. Rows are kept, removed and
    /// added as by <see cref="DetectAsync"/>. Stops without changing anything when what it looks at changes.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanScan), IncludeCancelCommand = true)]
    private async Task ScanAsync(CancellationToken cancellationToken)
    {
        ScanStatus = "Scanning…";
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _disposed.Token);
        var isRunning = true;
        var progress = new Progress<PaletteScanProgress>(p =>
        {
            if (isRunning) // reports can still arrive after the end
            {
                ScanStatus = $"Scanning… {p.Done} of {p.Total}";
            }
        });
        PaletteScan scan;
        try
        {
            scan = await _folder.ScanAsync(_settings, MatchColorsIn, progress, stop.Token);
            stop.Token.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException)
        {
            ScanStatus = null;
            return;
        }
        finally
        {
            isRunning = false;
        }

        ScanStatus = Describe(scan);
        if (scan.Colors.Count > 0)
        {
            ReplaceSources([.. scan.Colors.Select(static c => c.Color)], i => scan.Colors[i].Range);
        }
    }

    private static string Describe(PaletteScan scan)
    {
        if (scan.Scanned == 0)
        {
            return "None of the images could be read.";
        }

        var images = scan.Scanned == 1 ? "1 image" : $"{scan.Scanned} images";
        var failed = scan.Failed == 0 ? "" : $", {scan.Failed} couldn't be read";
        return $"Scanned {images}{failed}.{(scan.Colors.Count == 0 ? " No common colours found." : "")}";
    }

    /// <summary>Lists the found colours: matching rows keep their new colour and Keep, others go, new ones start on Keep.</summary>
    private void ReplaceSources(IReadOnlyList<RgbColor> found, Func<int, PaletteRange?> rangeOf)
    {
        var listed = Colors.Select(static c => c.ToEntry()).ToArray();
        var matches = _detector.Match([.. listed.Select(static c => c.Source)], found);
        var kept = listed.Zip(matches).Where(static p => p.Second >= 0)
            .Select(p => new PaletteEntry(found[p.Second], p.First.Target, p.First.Keep, rangeOf(p.Second)));
        var added = Enumerable.Range(0, found.Count).Where(i => !matches.Contains(i)).Select(i => new PaletteEntry(found[i], range: rangeOf(i)));
        ShowColors([.. kept, .. added]);
        Apply();
    }

    private void OnFolderImagesChanged(object? sender, EventArgs e)
    {
        ScanCommand.Cancel(); // it would describe the images from before
        ScanStatus = null;
        ScanCommand.NotifyCanExecuteChanged();
    }

    private void OnCurrentImageChanged(object? sender, EventArgs e)
    {
        DetectError = null;
        DetectCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void SetBrightness(PaletteBrightness brightness) => Brightness = brightness;

    [RelayCommand]
    private void SetMatchColorsIn(PaletteMatching matching) => MatchColorsIn = matching;

    /// <summary>Adds a row that changes nothing until its colours are picked.</summary>
    [RelayCommand]
    private void AddColor()
    {
        AddRow(new PaletteEntry(new RgbColor(128, 128, 128)));
        Apply();
    }

    [RelayCommand]
    private void RemoveColor(PaletteEntryViewModel row)
    {
        row.PropertyChanged -= OnRowChanged;
        Colors.Remove(row);
        Apply();
    }

    partial void OnTolerancePercentChanged(double value) => Apply();

    partial void OnBrightnessChanged(PaletteBrightness value)
    {
        OnPropertyChanged(nameof(IsMatchNewColor));
        OnPropertyChanged(nameof(IsKeepOriginal));
        Apply();
    }

    partial void OnMatchColorsInChanged(PaletteMatching value)
    {
        OnPropertyChanged(nameof(IsMatchOriginalImage));
        OnPropertyChanged(nameof(IsMatchImageSoFar));
        ScanCommand.Cancel();
        Apply();
    }

    partial void OnSourcePaletteChanged(PaletteSource value)
    {
        OnPropertyChanged(nameof(IsFixedPalette));
        OnPropertyChanged(nameof(IsAdjustPerImage));
        OnPropertyChanged(nameof(IsAverageOfImages));
        ScanCommand.Cancel();
        Apply();
    }

    private void OnRowChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PaletteEntryViewModel.IsUnchanged))
        {
            Apply();
        }
        else
        {
            _colorTimer.Stop();
            _colorTimer.Start();
        }
    }

    private void OnColorRested(object? sender, EventArgs e) => Apply();

    private void Apply()
    {
        if (_applying)
        {
            return;
        }

        _colorTimer.Stop();
        _applying = true; // the rows already show what is being applied
        try
        {
            _settings.Update(new PaletteRemapOptions([.. Colors.Select(static c => c.ToEntry())], TolerancePercent, Brightness, MatchColorsIn, SourcePalette));
        }
        finally
        {
            _applying = false;
        }
    }

    /// <summary>Keeps the view in sync when settings change elsewhere (e.g. restored from disk).</summary>
    private void OnSettingsChanged(object? sender, PaletteRemapOptions options)
    {
        if (_applying)
        {
            return;
        }

        _colorTimer.Stop();
        _applying = true;
        try
        {
            TolerancePercent = options.TolerancePercent;
            Brightness = options.Brightness;
            MatchColorsIn = options.MatchColorsIn;
            SourcePalette = options.SourcePalette;
            ShowColors(options.Colors);
        }
        finally
        {
            _applying = false;
        }
    }

    private void ShowColors(IReadOnlyList<PaletteEntry> colors)
    {
        foreach (var row in Colors)
        {
            row.PropertyChanged -= OnRowChanged;
        }

        Colors.Clear();
        foreach (var entry in colors)
        {
            AddRow(entry);
        }
    }

    private void AddRow(PaletteEntry entry)
    {
        var row = new PaletteEntryViewModel(entry);
        row.PropertyChanged += OnRowChanged;
        Colors.Add(row);
    }

    public void Dispose()
    {
        if (_colorTimer.IsEnabled)
        {
            Apply(); // a colour picked just before the step was left
        }

        _disposed.Cancel(); // not disposed itself: a running detection still looks at it
        _colorTimer.Tick -= OnColorRested;
        _currentImage.ImageChanged -= OnCurrentImageChanged;
        _folder.ImagesChanged -= OnFolderImagesChanged;
        _settings.Changed -= OnSettingsChanged;
        foreach (var row in Colors)
        {
            row.PropertyChanged -= OnRowChanged; // a picker closing late must not start the timer again
        }
    }
}
