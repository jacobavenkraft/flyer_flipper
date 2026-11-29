using FlyerFlipper.Core.Export;
using FlyerFlipper.Core.Source;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Pipeline;

/// <summary>Decision 28g: where each exported file goes, and which folders are refused.</summary>
public class ExportPlannerTests : IDisposable
{
    private readonly TempDirectory _temp = new();

    public ExportPlannerTests()
    {
        Root = Path.Combine(_temp.Path, "flyers");
        Output = Path.Combine(_temp.Path, "out");
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(Output);
    }

    public void Dispose() => _temp.Dispose();

    private string Root { get; }

    private string Output { get; }

    private ImageReference Image(string relative) => new(Path.Combine(Root, relative));

    private IReadOnlyList<ExportItem> Plan(IReadOnlyList<ImageReference> images, ImageFileFormat? format = null, bool recursive = false)
    {
        var items = ExportPlanner.Plan(images, new ImageSourceQuery(Root, recursive), Output, format, out var error);
        Assert.Null(error);
        return items!;
    }

    private string? Refusal(string? folder, bool recursive = false, IReadOnlyList<ImageReference>? images = null)
    {
        Assert.Null(ExportPlanner.Plan(images ?? [Image("a.png")], new ImageSourceQuery(Root, recursive), folder, null, out var error));
        return error;
    }

    [Fact]
    public void SameAsSource_KeepsEveryNameAndFormat()
    {
        var items = Plan([Image("a.jpeg"), Image("b.png"), Image("c.BMP"), Image("d.webp")]);

        Assert.Equal(["a.jpeg", "b.png", "c.BMP", "d.webp"], items.Select(i => Path.GetFileName(i.DestinationPath)));
        Assert.Equal([ImageFileFormat.Jpeg, ImageFileFormat.Png, ImageFileFormat.Bmp, ImageFileFormat.Webp], items.Select(i => i.Format));
        Assert.All(items, i => Assert.Equal(Output, Path.GetDirectoryName(i.DestinationPath)));
        Assert.All(items, i => Assert.Null(i.Problem));
    }

    [Fact]
    public void AnOverride_ChangesOnlyTheExtensionsThatDiffer()
    {
        var items = Plan([Image("a.png"), Image("b.jpeg"), Image("c.jpg")], ImageFileFormat.Jpeg);

        Assert.Equal(["a.jpg", "b.jpeg", "c.jpg"], items.Select(i => i.DisplayName));
        Assert.All(items, i => Assert.Equal(ImageFileFormat.Jpeg, i.Format));
    }

    [Fact]
    public void Subfolders_AreKept()
    {
        var items = Plan([Image("a.png"), Image(Path.Combine("2024", "a.png"))], recursive: true);

        Assert.Equal(Path.Combine(Output, "2024", "a.png"), items[1].DestinationPath);
        Assert.Equal(Path.Combine("2024", "a.png"), items[1].DisplayName);
        Assert.All(items, i => Assert.Null(i.Problem));
    }

    [Fact]
    public void TwoImagesEndingUpWithOneName_TheSecondIsNotExported()
    {
        var items = Plan([Image("a.jpg"), Image("a.png")], ImageFileFormat.Png);

        Assert.Null(items[0].Problem);
        Assert.Equal("a.jpg is already exported under this name.", items[1].Problem);
    }

    [Fact]
    public void ADestinationThatIsAnOriginal_IsNotExported()
    {
        // Exporting to the parent of the image folder, subfolders included: flyers/flyers/a.png would land
        // on flyers/a.png, an original.
        var nested = Path.Combine(Root, "flyers", "a.png");
        var original = Path.Combine(Root, "a.png");
        var items = ExportPlanner.Plan(
            [new ImageReference(original), new ImageReference(nested)], new ImageSourceQuery(Root, Recursive: true), _temp.Path, null, out _)!;

        Assert.Equal(Path.Combine(_temp.Path, "a.png"), items[0].DestinationPath);
        Assert.Null(items[0].Problem);
        Assert.Equal(original, items[1].DestinationPath);
        Assert.Equal("It would overwrite an original image.", items[1].Problem);
    }

    [Fact]
    public void TheImageFolder_IsRefused()
    {
        Assert.StartsWith("That is the image folder.", Refusal(Root));
        Assert.StartsWith("That is the image folder.", Refusal(Root + Path.DirectorySeparatorChar));
        Assert.StartsWith("That is the image folder.", Refusal(Path.Combine(Root, "sub", "..")));
    }

    [Fact]
    public void TheImageFolder_IsRefused_InAnyCase_WhereTheFileSystemIgnoresCase()
    {
        if (OperatingSystem.IsLinux())
        {
            return; // case matters there, so FLYERS is another folder (which does not exist)
        }

        Assert.StartsWith("That is the image folder.", Refusal(Root.ToUpperInvariant()));
    }

    [Fact]
    public void AFolderInsideTheImageFolder_IsRefusedOnlyWhenSubfoldersAreIncluded()
    {
        var inside = Directory.CreateDirectory(Path.Combine(Root, "exported")).FullName;

        Assert.StartsWith("That folder is inside the image folder", Refusal(inside, recursive: true));

        var items = ExportPlanner.Plan([Image("a.png")], new ImageSourceQuery(Root), inside, null, out var error);
        Assert.Null(error);
        Assert.Equal(Path.Combine(inside, "a.png"), items![0].DestinationPath);
    }

    [Fact]
    public void ASiblingFolderWhoseNameStartsTheSame_IsNotInside()
    {
        var sibling = Directory.CreateDirectory(Root + "-out").FullName;

        var items = ExportPlanner.Plan([Image("a.png")], new ImageSourceQuery(Root, Recursive: true), sibling, null, out var error);

        Assert.Null(error);
        Assert.Single(items!);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NoFolder_IsAnError(string? folder) => Assert.Equal("Choose a folder to export to.", Refusal(folder));

    [Fact]
    public void AMissingFolder_IsPlanned_ForTheCallerToCreate()
    {
        var missing = Path.Combine(_temp.Path, "new", "out");

        var items = ExportPlanner.Plan([Image("a.png")], new ImageSourceQuery(Root), missing, null, out var error);

        Assert.Null(error);
        Assert.Equal(Path.Combine(missing, "a.png"), items![0].DestinationPath);
        Assert.False(Directory.Exists(missing)); // planning creates nothing
    }

    [Theory]
    [InlineData("out")]
    [InlineData("./out")]
    public void ARelativePath_IsAnError(string folder)
        => Assert.Equal($"'{folder}' is not a full folder path.", Refusal(folder));

    [Fact]
    public void AFile_IsNotAFolder()
    {
        var file = _temp.CreateFile("out.txt");

        Assert.Equal($"'{file}' is a file, not a folder.", Refusal(file));
    }

    [Fact]
    public void NoImages_IsAnError() => Assert.Equal("There are no images to export.", Refusal(Output, images: []));
}
