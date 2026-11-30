using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Tests.TestSupport;
using FlyerFlipper.UI.ViewModels;
using Moq;

namespace FlyerFlipper.Tests.ViewModels;

/// <summary>The source options of the image-folder panel (decision 29): subfolders, formats, names.</summary>
public class ImageSourceOptionsTests
{
    private const string Folder = @"C:\flyers";

    private readonly Mock<IImageSource> _source = new();
    private readonly List<ImageSourceQuery> _queries = [];
    private readonly ImageCatalog _catalog;
    private readonly ImageSourceViewModel _vm;

    public ImageSourceOptionsTests()
    {
        _source.Setup(s => s.Enumerate(It.IsAny<ImageSourceQuery>(), It.IsAny<CancellationToken>()))
            .Returns((ImageSourceQuery q, CancellationToken _) =>
            {
                lock (_queries)
                {
                    _queries.Add(q);
                }

                return string.IsNullOrEmpty(q.FormatWildcard) ? [] : [new ImageReference(Path.Combine(q.RootPath, "a.png"))];
            });
        _catalog = new ImageCatalog(_source.Object);
        _vm = new ImageSourceViewModel(_catalog, new StubFolderPicker());
    }

    private Task LoadAsync(string folder = Folder)
    {
        _vm.FolderPath = folder;
        return _vm.LoadFolderCommand.ExecuteAsync(null);
    }

    private SourceFormatOptionViewModel Option(ImageFileFormat format) => _vm.FormatOptions.Single(o => o.Format == format);

    /// <summary>Changes made through the controls reload without being awaited; wait for that load to finish.</summary>
    private async Task SettleAsync(int queries)
    {
        var deadline = Environment.TickCount64 + 5000;
        while (_queries.Count < queries || _vm.StatusMessage == "Loading…")
        {
            Assert.True(Environment.TickCount64 < deadline, "The reload did not happen in time.");
            await Task.Delay(5);
        }
    }

    [Fact]
    public void Defaults_AllFormatsChecked_NoSubfolders_AnyName()
    {
        Assert.All(_vm.FormatOptions, o => Assert.True(o.IsChecked));
        Assert.Equal(["JPG", "PNG", "BMP", "WebP"], _vm.FormatOptions.Select(o => o.Label));
        Assert.Equal("JPG, PNG, BMP, WebP", _vm.FormatsText);
        Assert.False(_vm.IncludeSubfolders);
        Assert.Equal("*", _vm.NameWildcard);
        Assert.Equal(new SourceSettings(), _vm.Settings);
    }

    [Fact]
    public void FormatsText_FollowsTheChecks_AndNoneReadsNone()
    {
        var raised = new List<string?>();
        _vm.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        Option(ImageFileFormat.Jpeg).IsChecked = false;
        Option(ImageFileFormat.Bmp).IsChecked = false;
        Assert.Equal("PNG, WebP", _vm.FormatsText);
        Assert.Contains(nameof(ImageSourceViewModel.FormatsText), raised);

        Option(ImageFileFormat.Png).IsChecked = false;
        Option(ImageFileFormat.Webp).IsChecked = false;
        Assert.Equal("None", _vm.FormatsText);
    }

    [Fact]
    public async Task Load_UsesTheOptions()
    {
        _vm.IncludeSubfolders = true;
        Option(ImageFileFormat.Jpeg).IsChecked = false;
        _vm.NameWildcard = "IMG_*";

        await LoadAsync();

        Assert.Equal(new ImageSourceQuery(Folder, true, "*.png;*.bmp;*.webp", "IMG_*"), _queries.Last());
    }

    [Fact]
    public async Task OptionChanges_WithNoFolderLoaded_DoNotLoad()
    {
        _vm.IncludeSubfolders = true;
        _vm.IsFormatsDropDownOpen = true;
        Option(ImageFileFormat.Png).IsChecked = false;
        _vm.IsFormatsDropDownOpen = false;
        _vm.NameWildcard = "IMG_*";
        await _vm.CommitOptionsCommand.ExecuteAsync(null);

        Assert.Empty(_queries);
        Assert.Equal(new SourceSettings(true, [ImageFileFormat.Jpeg, ImageFileFormat.Bmp, ImageFileFormat.Webp], "IMG_*"), _vm.Settings);
    }

    [Fact]
    public async Task IncludeSubfolders_ReloadsAtOnce()
    {
        await LoadAsync();

        _vm.IncludeSubfolders = true;
        await SettleAsync(queries: 2);

        Assert.True(_queries.Last().Recursive);
    }

    [Fact]
    public async Task Formats_ApplyWhenTheDropDownCloses_NotWhileItIsOpen()
    {
        await LoadAsync();

        _vm.IsFormatsDropDownOpen = true;
        Option(ImageFileFormat.Jpeg).IsChecked = false;
        Option(ImageFileFormat.Webp).IsChecked = false;
        await Task.Delay(20);
        Assert.Single(_queries);

        _vm.IsFormatsDropDownOpen = false;
        await SettleAsync(queries: 2);

        Assert.Equal("*.png;*.bmp", _queries.Last().FormatWildcard);
    }

    [Fact]
    public async Task Formats_ClosingWithTheSameSelection_DoesNotReload()
    {
        await LoadAsync();

        _vm.IsFormatsDropDownOpen = true;
        Option(ImageFileFormat.Png).IsChecked = false;
        Option(ImageFileFormat.Png).IsChecked = true;
        _vm.IsFormatsDropDownOpen = false;
        await Task.Delay(50);

        Assert.Single(_queries);
    }

    [Fact]
    public async Task Names_ApplyOnCommit_NotWhileTyping()
    {
        await LoadAsync();

        _vm.NameWildcard = "IMG_";
        _vm.NameWildcard = "IMG_*";
        await Task.Delay(20);
        Assert.Single(_queries);

        await _vm.CommitOptionsCommand.ExecuteAsync(null);

        Assert.Equal(2, _queries.Count);
        Assert.Equal("IMG_*", _queries.Last().NameWildcard);
    }

    [Fact]
    public async Task Names_Cleared_BecomeStar_InTheBoxToo()
    {
        await LoadAsync();
        _vm.NameWildcard = "IMG_*";
        await _vm.CommitOptionsCommand.ExecuteAsync(null);

        _vm.NameWildcard = "   ";
        await _vm.CommitOptionsCommand.ExecuteAsync(null);

        Assert.Equal("*", _vm.NameWildcard);
        Assert.Equal("*", _queries.Last().NameWildcard);
    }

    [Fact]
    public async Task Load_TakesAnUncommittedNameEdit()
    {
        _vm.NameWildcard = "PIC_*";

        await LoadAsync();

        Assert.Equal("PIC_*", _queries.Single().NameWildcard);
        Assert.Equal("PIC_*", _vm.Settings.NameWildcard);
    }

    [Fact]
    public async Task Reload_UsesTheLoadedFolder_NotATypedPath()
    {
        await LoadAsync();
        _vm.FolderPath = @"C:\typed-but-not-loaded";

        _vm.NameWildcard = "IMG_*";
        await _vm.CommitOptionsCommand.ExecuteAsync(null);

        Assert.Equal(Folder, _queries.Last().RootPath);
        Assert.Equal(@"C:\typed-but-not-loaded", _vm.FolderPath);
    }

    [Fact]
    public async Task NoFormats_LoadsNothing_AndSaysWhy()
    {
        await LoadAsync();

        _vm.IsFormatsDropDownOpen = true;
        foreach (var option in _vm.FormatOptions)
        {
            option.IsChecked = false;
        }

        _vm.IsFormatsDropDownOpen = false;
        await SettleAsync(queries: 2);

        Assert.Equal(string.Empty, _queries.Last().FormatWildcard);
        Assert.Empty(_catalog.Images);
        Assert.False(_vm.HasError);
        Assert.Equal("No images: no formats are selected.", _vm.StatusMessage);
    }

    [Fact]
    public async Task SettingsChanged_IsRaisedOnlyWhenTheAppliedOptionsChange()
    {
        await LoadAsync();
        var raised = 0;
        _vm.SettingsChanged += (_, _) => raised++;

        _vm.NameWildcard = "*";
        await _vm.CommitOptionsCommand.ExecuteAsync(null);
        Assert.Equal(0, raised);

        _vm.NameWildcard = "IMG_*";
        await _vm.CommitOptionsCommand.ExecuteAsync(null);
        Assert.Equal(1, raised);
    }

    [Fact]
    public async Task ApplySettings_SetsTheControls_WithoutLoading()
    {
        await LoadAsync();
        var raised = 0;
        _vm.SettingsChanged += (_, _) => raised++;

        _vm.ApplySettings(new SourceSettings(true, [ImageFileFormat.Webp], " IMG_* "));

        Assert.True(_vm.IncludeSubfolders);
        Assert.Equal("IMG_*", _vm.NameWildcard);
        Assert.Equal("WebP", _vm.FormatsText);
        Assert.Equal(new SourceSettings(true, [ImageFileFormat.Webp], "IMG_*"), _vm.Settings);
        Assert.Equal(1, raised);

        await Task.Delay(50);
        Assert.Single(_queries);
    }
}
