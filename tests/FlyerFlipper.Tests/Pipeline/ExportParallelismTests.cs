using FlyerFlipper.Core.Export;

namespace FlyerFlipper.Tests.Pipeline;

/// <summary>Decision 33a: one fewer than the cores, 1 to 8 by default; a hand-set value in settings.json wins.</summary>
public class ExportParallelismTests
{
    [Fact]
    public void TheDefault_LeavesACoreFree_BetweenOneAndEight()
    {
        Assert.InRange(ExportParallelism.Default, 1, ExportParallelism.DefaultCeiling);
        Assert.Equal(Math.Clamp(Environment.ProcessorCount - 1, 1, 8), ExportParallelism.Default);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-3)]
    public void NoUsableValueInTheFile_KeepsTheDefault(int? setting)
        => Assert.Equal(ExportParallelism.Default, ExportParallelism.From(setting));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(12, 12)] // above the default's ceiling is allowed when set by hand
    [InlineData(1_000, ExportParallelism.Max)]
    public void TheFilesValue_IsUsed_UpToTheLimit(int setting, int expected)
        => Assert.Equal(expected, ExportParallelism.From(setting));

    [Fact]
    public void Preferences_DropAnUnusableValue()
        => Assert.Null(new ExportPreferences { Current = new ExportSettings { MaxParallelImages = 0 } }.Current.MaxParallelImages);
}
