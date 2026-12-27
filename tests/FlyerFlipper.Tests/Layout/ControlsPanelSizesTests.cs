using FlyerFlipper.Core.Layout;

namespace FlyerFlipper.Tests.Layout;

/// <summary>Slice 21: the controls panel's size per layout, shared by the window and the settings.</summary>
public class ControlsPanelSizesTests
{
    [Fact]
    public void BothStartAtTheMinimum()
    {
        var sizes = new ControlsPanelSizes();

        Assert.True(double.IsNaN(sizes.Vertical));
        Assert.True(double.IsNaN(sizes.Horizontal));
    }

    [Fact]
    public void EachLayout_KeepsItsOwnSize()
    {
        var sizes = new ControlsPanelSizes();

        sizes.Set(LayoutOrientation.Vertical, 420);
        sizes.Set(LayoutOrientation.Horizontal, 360);

        Assert.Equal(420, sizes.For(LayoutOrientation.Vertical));
        Assert.Equal(360, sizes.For(LayoutOrientation.Horizontal));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(ControlsPanelSizes.MaxSize + 1)]
    public void AnUnusableSize_MeansTheMinimum(double size)
    {
        var sizes = new ControlsPanelSizes();
        sizes.Set(LayoutOrientation.Vertical, 300);

        sizes.Set(LayoutOrientation.Vertical, size);

        Assert.True(double.IsNaN(sizes.Vertical));
    }

    [Fact]
    public void Changed_IsRaisedOnlyForARealChange()
    {
        var sizes = new ControlsPanelSizes();
        var raised = 0;
        sizes.Changed += (_, _) => raised++;

        sizes.Set(LayoutOrientation.Vertical, double.NaN); // already the minimum
        sizes.Set(LayoutOrientation.Vertical, 300);
        sizes.Set(LayoutOrientation.Vertical, 300);
        sizes.Set(LayoutOrientation.Vertical, -1); // to the minimum

        Assert.Equal(2, raised);
    }
}
