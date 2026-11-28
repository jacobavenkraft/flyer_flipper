using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using FlyerFlipper.UI.Dialogs;

namespace FlyerFlipper.Tests.Headless;

public class ChoiceDialogTests
{
    private static readonly ChoiceRequest Request = new("Replace file?", "a.png already exists. Replace it?", ["Replace", "Skip", "Cancel"], CancelIndex: 2);

    /// <summary>Shows the dialog modally over a real window and returns it with the pending answer.</summary>
    private static (ChoiceDialogWindow Dialog, Task<int?> Answer, Window Owner) Show()
    {
        var owner = new Window();
        owner.Show();
        var dialog = new ChoiceDialogWindow(Request);
        var answer = dialog.ShowDialog<int?>(owner);
        Dispatcher.UIThread.RunJobs();
        return (dialog, answer, owner);
    }

    private static void Press(Window window, PhysicalKey key)
    {
        // Press only: the key closes the dialog, after which there is no window left to release it on.
        window.KeyPressQwerty(key, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void ShowsTheTitleMessageAndOneButtonPerChoice_InOrder()
    {
        var (dialog, _, owner) = Show();

        var texts = dialog.GetLogicalDescendants().OfType<TextBlock>().Where(t => t.Name is not null).ToDictionary(t => t.Name!, t => t.Text);
        Assert.Equal("Replace file?", texts["ChoiceTitle"]);
        Assert.Equal("a.png already exists. Replace it?", texts["ChoiceMessage"]);

        var buttons = dialog.GetLogicalDescendants().OfType<Button>().ToList();
        Assert.Equal(["Replace", "Skip", "Cancel"], buttons.Select(b => (string)b.Content!));
        Assert.True(buttons[0].IsDefault);
        Assert.True(buttons[2].IsCancel);

        dialog.Close();
        owner.Close();
    }

    [AvaloniaTheory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ClickingAButton_AnswersWithItsIndex(int index)
    {
        var (dialog, answer, owner) = Show();

        var button = dialog.GetLogicalDescendants().OfType<Button>().Single(b => b.Name == $"Choice{index}");
        button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(index, await answer);
        owner.Close();
    }

    [AvaloniaFact]
    public async Task Escape_AnswersCancel()
    {
        var (dialog, answer, owner) = Show();

        Press(dialog, PhysicalKey.Escape);

        Assert.Equal(2, await answer);
        owner.Close();
    }

    [AvaloniaFact]
    public async Task Enter_AnswersTheFirstChoice()
    {
        var (dialog, answer, owner) = Show();

        Press(dialog, PhysicalKey.Enter);

        Assert.Equal(0, await answer);
        owner.Close();
    }

    [AvaloniaFact]
    public async Task ClosingWithoutChoosing_GivesNoAnswer_WhichTheServiceTreatsAsCancel()
    {
        var (dialog, answer, owner) = Show();

        dialog.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.Null(await answer);
        owner.Close();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void ARequest_MustCancelToOneOfItsOwnChoices(int cancelIndex)
        => Assert.Throws<ArgumentOutOfRangeException>(() => new ChoiceRequest("t", "m", ["A", "B", "C"], cancelIndex));

    [Fact]
    public void ARequest_NeedsAtLeastOneChoice()
        => Assert.Throws<ArgumentOutOfRangeException>(() => new ChoiceRequest("t", "m", [], 0));

    [AvaloniaFact]
    public async Task ThePositioner_CentresTheDialogOnItsOwner_AndRevealsIt()
    {
        var owner = new Window { Width = 900, Height = 700, Position = new Avalonia.PixelPoint(150, 80) };
        owner.Show();
        var dialog = new ChoiceDialogWindow(Request);
        DialogPositioner.CenterOn(dialog, owner);

        _ = dialog.ShowDialog<int?>(owner);
        await AppHarness.WaitUntilAsync(() => dialog.Opacity == 1);

        var expected = DialogPositioner.Target(dialog, owner);
        Assert.NotNull(expected); // the headless platform reports a screen
        Assert.Equal(expected, dialog.Position);

        // Centred on the owner, not on the screen's origin (the WSLg symptom was the top-left corner).
        var ownerCentreX = owner.Position.X + (int)(owner.Width / 2);
        var dialogCentreX = dialog.Position.X + (int)(dialog.ClientSize.Width / 2);
        Assert.InRange(dialogCentreX, ownerCentreX - 2, ownerCentreX + 2);

        dialog.Close();
        owner.Close();
    }
}
