using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Imaging;
using FlyerFlipper.Tests.TestSupport;
using FlyerFlipper.UI.Dialogs;
using FlyerFlipper.UI.ViewModels;

namespace FlyerFlipper.Tests.Headless;

public class SaveImageUiTests : IDisposable
{
    private readonly TempDirectory _temp = new();

    public void Dispose() => _temp.Dispose();

    private static async Task<AppHarness> SingleViewAsync(int imageCount = 2, int index = 0)
    {
        var app = new AppHarness();
        await app.LoadFolderAsync(imageCount);
        app.Viewport.ShowSingle(index);
        Dispatcher.UIThread.RunJobs();
        return app;
    }

    private static async Task SaveAsync(AppHarness app)
    {
        await app.SaveImage.SaveImageAsCommand.ExecuteAsync(null);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public async Task SaveImageAs_IsAvailableWheneverThereIsACurrentImage_InEitherView()
    {
        using var app = new AppHarness();
        Assert.False(app.SaveImage.SaveImageAsCommand.CanExecute(null)); // nothing loaded

        await app.LoadFolderAsync(2);
        Assert.True(app.SaveImage.SaveImageAsCommand.CanExecute(null)); // the grid, first image selected

        app.Viewport.ShowSingle(0);
        Assert.True(app.SaveImage.SaveImageAsCommand.CanExecute(null));

        app.Viewport.ShowGrid();
        Assert.True(app.SaveImage.SaveImageAsCommand.CanExecute(null));

        await app.LoadFolderAsync(0);
        Assert.False(app.SaveImage.SaveImageAsCommand.CanExecute(null)); // an empty folder
    }

    [AvaloniaFact]
    public async Task InTheGrid_SaveAs_SavesTheSelectedThumbnail()
    {
        using var app = new AppHarness();
        await app.LoadFolderAsync(3);
        app.Viewport.Select(2);
        app.SaveFilePicker.NextPath = null; // cancel: only the request matters here

        await app.SaveImage.SaveImageAsCommand.ExecuteAsync(null);

        Assert.Equal("image02.png", app.SaveFilePicker.LastRequest!.SuggestedFileName);
    }

    [AvaloniaFact]
    public async Task FileMenu_OffersSaveImageAs_OnceImagesAreLoaded()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();

        // Opened first: an item in a closed menu is not in the visual tree, and only re-reads its
        // command's CanExecute once it is (the existing View-menu items behave the same way).
        var file = window.GetLogicalDescendants().OfType<MenuItem>().Single(m => (m.Header as string) == "_File");
        var item = file.Items.OfType<MenuItem>().Single(m => (m.Header as string) == "_Save Image As…");
        Assert.Equal("Ctrl+S", item.InputGesture?.ToString());

        file.Open();
        Dispatcher.UIThread.RunJobs();
        Assert.False(item.IsEffectivelyEnabled);
        file.Close();

        await app.LoadFolderAsync(2); // the grid, first image selected
        file.Open();
        Dispatcher.UIThread.RunJobs();
        Assert.True(item.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public async Task TheDialog_SuggestsTheSourceNameFormatAndFolder()
    {
        using var app = await SingleViewAsync(index: 1);

        await SaveAsync(app); // cancelled: NextPath is null

        var request = app.SaveFilePicker.LastRequest!;
        Assert.Equal("image01.png", request.SuggestedFileName);
        Assert.Equal(ImageFileFormat.Png, request.DefaultFormat);
        Assert.Equal(AppHarness.Folder, request.StartIn);
    }

    [AvaloniaFact]
    public async Task Cancelling_WritesNothingAndShowsNothing()
    {
        using var app = await SingleViewAsync();

        await SaveAsync(app);

        Assert.Equal(1, app.SaveFilePicker.Calls);
        Assert.False(app.SaveImage.HasStatus);
        Assert.Empty(Directory.GetFiles(_temp.Path));
    }

    [AvaloniaTheory]
    [InlineData("saved.png", ImageFileFormat.Png)]
    [InlineData("saved.jpg", ImageFileFormat.Jpeg)]
    [InlineData("saved.bmp", ImageFileFormat.Bmp)]
    [InlineData("saved.webp", ImageFileFormat.Webp)]
    public async Task Saving_WritesTheProcessedImage_InTheChosenExtensionsFormat(string fileName, ImageFileFormat expected)
    {
        using var app = await SingleViewAsync();
        app.InvertSettings.Update(new InvertOptions(Enabled: true));
        var destination = Path.Combine(_temp.Path, fileName);
        app.SaveFilePicker.NextPath = destination;

        await SaveAsync(app);

        Assert.Equal($"Saved {fileName}", app.SaveImage.StatusMessage);
        Assert.False(app.SaveImage.IsError);

        // Full resolution (the fake loader's 60x80), not a thumbnail, in the format the extension names.
        var saved = new SkiaImageLoader().Load(new ImageReference(destination)).Buffer;
        Assert.Equal((60, 80), (saved.Width, saved.Height));
        using var stream = File.OpenRead(destination);
        using var codec = SkiaSharp.SKCodec.Create(stream);
        Assert.Equal(expected.ToString(), codec.EncodedFormat.ToString());
    }

    [AvaloniaFact]
    public async Task AfterASave_TheNextDialogStartsInThatFolder()
    {
        using var app = await SingleViewAsync();
        app.SaveFilePicker.NextPath = Path.Combine(_temp.Path, "first.png");
        await SaveAsync(app);

        app.SaveFilePicker.NextPath = null;
        await SaveAsync(app);

        Assert.Equal(_temp.Path, app.SaveFilePicker.LastRequest!.StartIn);
    }

    [AvaloniaFact]
    public async Task TheSaveFolder_IsRemembered_SoItSurvivesARestart()
    {
        using var app = await SingleViewAsync();
        app.SaveFilePicker.NextPath = Path.Combine(_temp.Path, "first.png");

        await SaveAsync(app);

        // Kept in the persisted preferences, not only in memory.
        Assert.Equal(_temp.Path, app.Export.Current.SaveFolder);
    }

    [AvaloniaFact]
    public async Task ARememberedSaveFolder_IsWhereTheDialogStarts()
    {
        using var app = await SingleViewAsync();
        app.Export.Current = new ExportSettings(SaveFolder: _temp.Path);

        await SaveAsync(app);

        Assert.Equal(_temp.Path, app.SaveFilePicker.LastRequest!.StartIn);
    }

    [AvaloniaFact]
    public async Task BeforeTheFirstSave_TheDialogStartsInTheExportFolder()
    {
        using var app = await SingleViewAsync();
        app.Export.Current = new ExportSettings(OutputFolder: _temp.Path);

        await SaveAsync(app);

        Assert.Equal(_temp.Path, app.SaveFilePicker.LastRequest!.StartIn);
    }

    [AvaloniaFact]
    public async Task RememberedFoldersThatAreGone_FallBackToTheImagesFolder()
    {
        using var app = await SingleViewAsync();
        var gone = Path.Combine(_temp.Path, "deleted");
        app.Export.Current = new ExportSettings(OutputFolder: gone, SaveFolder: gone);

        await SaveAsync(app);

        Assert.Equal(AppHarness.Folder, app.SaveFilePicker.LastRequest!.StartIn);
    }

    [AvaloniaTheory]
    [InlineData("saved.tif", "Cannot save as '.tif'")]
    [InlineData("saved", "has no extension")]
    public async Task AnUnwritableExtension_IsReported_AndNothingIsWritten(string fileName, string expectedMessage)
    {
        using var app = await SingleViewAsync();
        app.SaveFilePicker.NextPath = Path.Combine(_temp.Path, fileName);

        await SaveAsync(app);

        Assert.True(app.SaveImage.IsError);
        Assert.Contains(expectedMessage, app.SaveImage.StatusMessage);
        Assert.Empty(Directory.GetFiles(_temp.Path));
    }

    [AvaloniaFact]
    public async Task AFailedLoad_IsReported()
    {
        using var app = await SingleViewAsync();
        app.Loader.Failing[app.Viewport.CurrentImage!.FullPath] = true;
        app.SaveFilePicker.NextPath = Path.Combine(_temp.Path, "saved.png");

        await SaveAsync(app);

        Assert.True(app.SaveImage.IsError);
        Assert.StartsWith("Could not save saved.png:", app.SaveImage.StatusMessage);
    }

    [AvaloniaFact]
    public async Task TheSavedMessage_GoesAwayByItself_ButAnErrorStays()
    {
        using var app = await SingleViewAsync();
        app.SaveFilePicker.NextPath = Path.Combine(_temp.Path, "saved.png");
        await SaveAsync(app);
        Assert.True(app.SaveImage.HasStatus);

        app.Time.Advance(SaveImageViewModel.SuccessMessageDuration);
        await AppHarness.WaitUntilAsync(() => !app.SaveImage.HasStatus);

        app.SaveFilePicker.NextPath = Path.Combine(_temp.Path, "saved.tif");
        await SaveAsync(app);
        app.Time.Advance(SaveImageViewModel.SuccessMessageDuration * 2);
        Dispatcher.UIThread.RunJobs();
        Assert.True(app.SaveImage.IsError);

        app.SaveImage.DismissStatusCommand.Execute(null);
        Assert.False(app.SaveImage.HasStatus);
    }

    [AvaloniaFact]
    public async Task TheStatus_IsShownOverTheViewport()
    {
        using var app = await SingleViewAsync();
        var window = app.ShowWindow();
        app.SaveFilePicker.NextPath = Path.Combine(_temp.Path, "saved.png");

        await SaveAsync(app);

        var text = window.GetLogicalDescendants().OfType<TextBlock>().Single(t => t.Name == "SaveStatusText");
        Assert.Equal("Saved saved.png", text.Text);
        Assert.True(text.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task CtrlS_InSingleView_OpensTheDialog()
    {
        using var app = await SingleViewAsync();
        var window = app.ShowWindow();

        window.KeyPressQwerty(Avalonia.Input.PhysicalKey.S, Avalonia.Input.RawInputModifiers.Control);
        window.KeyReleaseQwerty(Avalonia.Input.PhysicalKey.S, Avalonia.Input.RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(1, app.SaveFilePicker.Calls);
    }

    private static string EncodedFormat(string path)
    {
        using var stream = File.OpenRead(path);
        using var codec = SkiaSharp.SKCodec.Create(stream);
        return codec.EncodedFormat.ToString();
    }

    [AvaloniaFact]
    public async Task ChangingOnlyTheFileType_SavesUnderTheSelectedTypesExtension()
    {
        // The WSLg managed dialog: the type was switched to BMP but the suggested ".png" stayed in the name.
        using var app = await SingleViewAsync();
        app.SaveFilePicker.NextPath = Path.Combine(_temp.Path, "image00.png");
        app.SaveFilePicker.NextSelectedFormat = ImageFileFormat.Bmp;

        await SaveAsync(app);

        var expected = Path.Combine(_temp.Path, "image00.bmp");
        Assert.Equal("Saved image00.bmp", app.SaveImage.StatusMessage);
        Assert.Equal("Bmp", EncodedFormat(expected));
        Assert.False(File.Exists(Path.Combine(_temp.Path, "image00.png")));
        Assert.Empty(app.Choices.Requests); // nothing there to replace
    }

    /// <summary>One dialog answer: a file in the temp folder with a selected type.</summary>
    private SaveFileResult Answer(string fileName, ImageFileFormat selected) => new(Path.Combine(_temp.Path, fileName), selected);

    [AvaloniaFact]
    public async Task ARenamedTarget_ThatExists_IsReplacedOnlyAfterConfirming()
    {
        using var app = await SingleViewAsync();
        var existing = _temp.CreateFile("image00.bmp", [1, 2, 3]);
        app.SaveFilePicker.Answers.Enqueue(Answer("image00.png", ImageFileFormat.Bmp));
        app.Choices.NextAnswer = "Replace";

        await SaveAsync(app);

        // Asked once, by the app, about the file it actually writes.
        var request = Assert.Single(app.Choices.Requests);
        Assert.Equal("Replace file?", request.Title);
        Assert.Contains("image00.bmp already exists", request.Message);
        Assert.Equal(["Replace", "No"], request.Choices);
        Assert.Equal("Bmp", EncodedFormat(existing));
    }

    [AvaloniaFact]
    public async Task AnExistingFile_IsAlwaysAskedAbout_EvenWhenNotRenamed()
    {
        // The dialog's own prompt is off (decision 28f), so the app asks for every existing target.
        using var app = await SingleViewAsync();
        _temp.CreateFile("image00.png", [1, 2, 3]);
        app.SaveFilePicker.Answers.Enqueue(Answer("image00.png", ImageFileFormat.Png));
        app.Choices.NextAnswer = "Replace";

        await SaveAsync(app);

        Assert.Contains("image00.png already exists", Assert.Single(app.Choices.Requests).Message);
        Assert.Equal("Png", EncodedFormat(Path.Combine(_temp.Path, "image00.png")));
    }

    [AvaloniaFact]
    public async Task OnlyTheFinalName_IsAskedAbout_NotTheNameTheDialogReturned()
    {
        // The user's WSLg case: image00.png exists, but PNG was switched to BMP and image00.bmp is free.
        using var app = await SingleViewAsync();
        _temp.CreateFile("image00.png", [1, 2, 3]);
        app.SaveFilePicker.Answers.Enqueue(Answer("image00.png", ImageFileFormat.Bmp));

        await SaveAsync(app);

        Assert.Empty(app.Choices.Requests);
        Assert.Equal("Bmp", EncodedFormat(Path.Combine(_temp.Path, "image00.bmp")));
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(Path.Combine(_temp.Path, "image00.png")));
    }

    [AvaloniaFact]
    public async Task AnsweringNo_ReopensTheDialog_OnTheFinalNameFolderAndType()
    {
        using var app = await SingleViewAsync();
        var existing = _temp.CreateFile("image00.bmp", [1, 2, 3]);
        app.SaveFilePicker.Answers.Enqueue(Answer("image00.png", ImageFileFormat.Bmp));
        app.SaveFilePicker.Answers.Enqueue(null); // then the user cancels the reopened dialog
        app.Choices.NextAnswer = "No";

        await SaveAsync(app);

        Assert.Equal(2, app.SaveFilePicker.Calls);
        Assert.Equal(new SaveFileRequest("image00.bmp", _temp.Path, ImageFileFormat.Bmp), app.SaveFilePicker.LastRequest);
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(existing));
        Assert.False(app.SaveImage.HasStatus);
        Assert.Single(Directory.GetFiles(_temp.Path));
    }

    [AvaloniaFact]
    public async Task DismissingThePrompt_CountsAsNo()
    {
        using var app = await SingleViewAsync();
        _temp.CreateFile("image00.png", [1, 2, 3]);
        app.SaveFilePicker.Answers.Enqueue(Answer("image00.png", ImageFileFormat.Png));
        app.SaveFilePicker.Answers.Enqueue(null);
        app.Choices.NextAnswer = null; // Escape or closing the prompt

        await SaveAsync(app);

        Assert.Equal(2, app.SaveFilePicker.Calls);
    }

    [AvaloniaFact]
    public async Task AfterNo_ADifferentNameIsSaved()
    {
        using var app = await SingleViewAsync();
        var existing = _temp.CreateFile("image00.png", [1, 2, 3]);
        app.SaveFilePicker.Answers.Enqueue(Answer("image00.png", ImageFileFormat.Png));
        app.SaveFilePicker.Answers.Enqueue(Answer("other.png", ImageFileFormat.Png));
        app.Choices.NextAnswer = "No";

        await SaveAsync(app);

        Assert.Single(app.Choices.Requests); // other.png was free, so no second question
        Assert.Equal("Saved other.png", app.SaveImage.StatusMessage);
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(existing));
        Assert.Equal("Png", EncodedFormat(Path.Combine(_temp.Path, "other.png")));
    }

    [AvaloniaFact]
    public async Task BothNamesExisting_StillAsksOnlyOnce()
    {
        // The user's double-prompt case: image00.png and image00.bmp both exist; PNG switched to BMP.
        using var app = await SingleViewAsync();
        _temp.CreateFile("image00.png", [1, 2, 3]);
        _temp.CreateFile("image00.bmp", [1, 2, 3]);
        app.SaveFilePicker.Answers.Enqueue(Answer("image00.png", ImageFileFormat.Bmp));
        app.Choices.NextAnswer = "Replace";

        await SaveAsync(app);

        Assert.Contains("image00.bmp", Assert.Single(app.Choices.Requests).Message);
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(Path.Combine(_temp.Path, "image00.png")));
    }
}
