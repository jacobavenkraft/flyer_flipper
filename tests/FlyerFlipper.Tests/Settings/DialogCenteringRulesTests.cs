using FlyerFlipper.Core.Settings;

namespace FlyerFlipper.Tests.Settings;

public class DialogCenteringRulesTests
{
    private static readonly ScreenArea Screen = new(0, 0, 1920, 1040);

    [Fact]
    public void CentresOnTheOwner()
        => Assert.Equal((550, 400), WindowPlacementRules.CenterDialog(new WindowArea(100, 200, 1300, 600), 400, 200, Screen));

    [Fact]
    public void WithNoOwner_CentresOnTheScreen()
        => Assert.Equal((760, 420), WindowPlacementRules.CenterDialog(null, 400, 200, Screen));

    [Fact]
    public void AnOwnerHangingOffTheScreen_StillGetsADialogFullyOnIt()
    {
        // Owner mostly off the right and bottom edges: its centre would put the dialog partly off-screen.
        var (x, y) = WindowPlacementRules.CenterDialog(new WindowArea(1700, 950, 800, 600), 400, 200, Screen);

        Assert.Equal((1520, 840), (x, y));
    }

    [Fact]
    public void AnOwnerOffTheTopLeft_IsClampedToTheScreensOrigin()
        => Assert.Equal((0, 0), WindowPlacementRules.CenterDialog(new WindowArea(-900, -500, 600, 400), 400, 200, Screen));

    [Fact]
    public void ADialogBiggerThanTheScreen_KeepsItsTopLeftVisible()
        => Assert.Equal((0, 0), WindowPlacementRules.CenterDialog(new WindowArea(0, 0, 1920, 1040), 2400, 1200, Screen));

    [Fact]
    public void WorksOnASecondMonitorWithANegativeOrigin()
    {
        var left = new ScreenArea(-1920, 0, 1920, 1080);

        Assert.Equal((-1160, 440), WindowPlacementRules.CenterDialog(new WindowArea(-1920, 0, 1920, 1080), 400, 200, left));
    }
}
