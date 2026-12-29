using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using FlyerFlipper.UI.Behaviors;

namespace FlyerFlipper.Tests.Behaviors;

public class TextInputTests
{
    [AvaloniaFact]
    public void Enter_RunsTheCommand_ButTypingDoesNot()
    {
        using var box = new CommandBox();

        box.Window.KeyTextInput("IMG_*");
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(box.Committed);

        box.Press(PhysicalKey.Enter);
        Assert.Equal(["IMG_*"], box.Committed);
        Assert.Equal(0, box.UnhandledEnters);
    }

    [AvaloniaFact]
    public void LosingFocus_RunsTheCommand()
    {
        using var box = new CommandBox();

        box.Window.KeyTextInput("IMG_*");
        box.Other.Focus();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(["IMG_*"], box.Committed);
    }

    [AvaloniaFact]
    public void EnterWithAModifier_IsLeftAlone()
    {
        using var box = new CommandBox();

        box.Press(PhysicalKey.Enter, RawInputModifiers.Control);

        Assert.Empty(box.Committed);
        Assert.Equal(1, box.UnhandledEnters);
    }

    [AvaloniaFact]
    public void ACommandThatCannotRun_IsNotRun_AndLeavesEnterToOthers()
    {
        using var box = new CommandBox { CanCommit = false };

        box.Press(PhysicalKey.Enter);
        box.Other.Focus();

        Assert.Empty(box.Committed);
        Assert.Equal(1, box.UnhandledEnters);
    }

    [AvaloniaFact]
    public void WithoutTheCommand_NothingRunsAnyMore()
    {
        using var box = new CommandBox();
        TextInput.SetCommitCommand(box.Box, null);

        box.Press(PhysicalKey.Enter);
        box.Other.Focus();

        Assert.Empty(box.Committed);
    }

    /// <summary>A focused text box with a commit command that records the text it saw.</summary>
    private sealed class CommandBox : IDisposable
    {
        public CommandBox()
        {
            TextInput.SetCommitCommand(Box, new RelayCommand(() => Committed.Add(Box.Text), () => CanCommit));
            Window = new Window { Content = new StackPanel { Children = { Box, Other } } };
            Window.KeyDown += (_, e) => UnhandledEnters += e.Key == Key.Enter ? 1 : 0;
            Window.Show();
            Box.Focus();
            Dispatcher.UIThread.RunJobs();
        }

        public bool CanCommit { get; init; } = true;

        public TextBox Box { get; } = new();

        public Button Other { get; } = new();

        public Window Window { get; }

        public List<string?> Committed { get; } = [];

        public int UnhandledEnters { get; private set; }

        public void Press(PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            Window.KeyPressQwerty(key, modifiers);
            Window.KeyReleaseQwerty(key, modifiers);
            Dispatcher.UIThread.RunJobs();
        }

        public void Dispose() => Window.Close();
    }
}
