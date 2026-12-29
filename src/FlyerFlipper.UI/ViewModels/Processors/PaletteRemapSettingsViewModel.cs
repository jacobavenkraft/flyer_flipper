using System.Collections.ObjectModel;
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

    public PaletteEntryViewModel(PaletteEntry entry)
    {
        _source = ToColor(entry.Source);
        _target = ToColor(entry.Target ?? entry.Source);
        _isUnchanged = entry.Keep;
    }

    // A kept colour whose new colour is still its own has none picked.
    public PaletteEntry ToEntry() => new(ToRgb(Source), IsUnchanged && Target == Source ? null : ToRgb(Target), IsUnchanged);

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

    public PaletteRemapSettingsViewModel(
        ProcessorSettings<PaletteRemapOptions> settings, ICurrentImagePalette currentImage, IPaletteDetector detector)
    {
        _settings = settings;
        _currentImage = currentImage;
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

        var listed = Colors.Select(static c => c.ToEntry()).ToArray();
        var matches = _detector.Match([.. listed.Select(static c => c.Source)], detected);
        var kept = listed.Zip(matches).Where(static p => p.Second >= 0)
            .Select(p => new PaletteEntry(detected[p.Second], p.First.Target, p.First.Keep));
        var added = detected.Where((_, i) => !matches.Contains(i)).Select(static c => new PaletteEntry(c));
        ShowColors([.. kept, .. added]);
        Apply();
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
        Apply();
    }

    partial void OnSourcePaletteChanged(PaletteSource value)
    {
        OnPropertyChanged(nameof(IsFixedPalette));
        OnPropertyChanged(nameof(IsAdjustPerImage));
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
        _settings.Changed -= OnSettingsChanged;
    }
}
