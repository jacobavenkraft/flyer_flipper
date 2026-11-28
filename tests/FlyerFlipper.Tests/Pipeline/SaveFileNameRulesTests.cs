using FlyerFlipper.Core.Export;
using FlyerFlipper.Tests.TestSupport;

namespace FlyerFlipper.Tests.Pipeline;

/// <summary>The four cases agreed with the user for reconciling a save dialog's name and file type.</summary>
public class SaveFileNameRulesTests
{
    private static readonly string Folder = TestPaths.Folder("out");

    private static string In(string fileName) => Path.Combine(Folder, fileName);

    [Fact]
    public void TheSuggestedExtension_WithAnotherTypeSelected_TakesTheSelectedType()
    {
        // The WSLg case: the user switched JPEG to PNG and the managed dialog left ".jpg" in the name.
        var target = SaveFileNameRules.Resolve(In("image01.jpg"), ImageFileFormat.Png, "image01.jpg", out _);

        Assert.Equal(new SaveTarget(In("image01.png"), ImageFileFormat.Png), target);
    }

    [Fact]
    public void TheSuggestedExtension_StillCounts_AfterTheNameItselfWasEdited()
        => Assert.Equal(
            new SaveTarget(In("poster.bmp"), ImageFileFormat.Bmp),
            SaveFileNameRules.Resolve(In("poster.jpg"), ImageFileFormat.Bmp, "image01.jpg", out _));

    [Fact]
    public void NameAndTypeAgreeing_ChangesNothing()
        => Assert.Equal(
            new SaveTarget(In("image01.jpg"), ImageFileFormat.Jpeg),
            SaveFileNameRules.Resolve(In("image01.jpg"), ImageFileFormat.Jpeg, "image01.jpg", out _));

    [Fact]
    public void ATypedExtension_WinsOverTheSelectedType()
        => Assert.Equal(
            new SaveTarget(In("poster.webp"), ImageFileFormat.Webp),
            SaveFileNameRules.Resolve(In("poster.webp"), ImageFileFormat.Png, "image01.jpg", out _));

    [Fact]
    public void TheExtensionComparison_IgnoresCase()
        => Assert.Equal(In("image01.png"), SaveFileNameRules.Resolve(In("image01.JPG"), ImageFileFormat.Png, "image01.jpg", out _)!.Path);

    [Fact]
    public void JpegAndJpg_AreTheSameType_SoNotARename()
        => Assert.Equal(
            new SaveTarget(In("image01.jpeg"), ImageFileFormat.Jpeg),
            SaveFileNameRules.Resolve(In("image01.jpeg"), ImageFileFormat.Jpeg, "image01.jpeg", out _));

    [Theory]
    [InlineData("image01")]
    [InlineData("image01.")]
    public void NoExtension_TakesTheSelectedTypes(string fileName)
        => Assert.Equal(
            new SaveTarget(In("image01.bmp"), ImageFileFormat.Bmp),
            SaveFileNameRules.Resolve(In(fileName), ImageFileFormat.Bmp, "image01.jpg", out _));

    [Fact]
    public void WithNoTypeReported_TheNameDecides()
        => Assert.Equal(
            new SaveTarget(In("image01.jpg"), ImageFileFormat.Jpeg),
            SaveFileNameRules.Resolve(In("image01.jpg"), selectedFormat: null, "image01.jpg", out _));

    [Fact]
    public void NoExtensionAndNoType_IsAnError()
    {
        Assert.Null(SaveFileNameRules.Resolve(In("image01"), selectedFormat: null, "image01.jpg", out var error));
        Assert.Contains("has no extension", error);
    }

    [Fact]
    public void AnExtensionWeCannotWrite_IsAnError_WhateverTheType()
    {
        Assert.Null(SaveFileNameRules.Resolve(In("image01.tif"), ImageFileFormat.Png, "image01.jpg", out var error));
        Assert.Contains("Cannot save as '.tif'", error);
    }
}
