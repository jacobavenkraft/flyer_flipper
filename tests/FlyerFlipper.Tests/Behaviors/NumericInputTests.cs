using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.ComponentModel;
using FlyerFlipper.UI.Behaviors;
using FlyerFlipper.UI.Views.Processors;

namespace FlyerFlipper.Tests.Behaviors;

public partial class NumericInputTests
{
    [AvaloniaFact]
    public void Typing_DoesNotCommit_UntilEnter()
    {
        var (window, input, source) = Show();

        Type(window, input, "42");
        Assert.Equal(10, source.Value);

        Press(window, PhysicalKey.Enter);
        Assert.Equal(42, source.Value);
        window.Close();
    }

    [AvaloniaFact]
    public void LosingFocus_Commits()
    {
        var (window, input, source) = Show();

        Type(window, input, "42");
        window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Other").Focus();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(42, source.Value);
        window.Close();
    }

    [AvaloniaFact]
    public void ArrowKeys_CommitTheSteppedValue()
    {
        var (window, input, source) = Show();
        TextBoxOf(input).Focus();

        Press(window, PhysicalKey.ArrowUp);
        Assert.Equal(15, source.Value);

        Press(window, PhysicalKey.ArrowDown);
        Press(window, PhysicalKey.ArrowDown);
        Assert.Equal(5, source.Value);
        window.Close();
    }

    [AvaloniaFact]
    public void SpinnerButton_CommitsTheSteppedValue()
    {
        var (window, input, source) = Show();

        var increase = input.GetVisualDescendants().OfType<RepeatButton>().Single(b => b.Name == "PART_IncreaseButton");
        increase.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(15, source.Value);
        window.Close();
    }

    [AvaloniaFact]
    public void TurnedOffAgain_EnterAndSpinsNoLongerCommit()
    {
        var (window, input, source) = Show();
        NumericInput.SetCommitOnEnterOrSpin(input, false);

        Type(window, input, "42");
        Press(window, PhysicalKey.Enter);
        Press(window, PhysicalKey.ArrowUp);

        Assert.Equal(10, source.Value);
        window.Close();
    }

    /// <summary>Guards against a new settings view with a number box that forgets the property (as Warp once did).</summary>
    [AvaloniaFact]
    public void EveryNumberBoxInTheProcessorSettingsViews_UsesIt()
    {
        var inputs = typeof(ResizeSettingsView).Assembly.GetTypes()
            .Where(t => t.Namespace == typeof(ResizeSettingsView).Namespace && t.IsSubclassOf(typeof(UserControl)))
            .SelectMany(t => ((UserControl)Activator.CreateInstance(t)!).GetLogicalDescendants().OfType<NumericUpDown>()
                .Select(input => (View: t.Name, Input: input)))
            .ToList();

        Assert.NotEmpty(inputs);
        Assert.All(inputs, i => Assert.True(NumericInput.GetCommitOnEnterOrSpin(i.Input), $"{i.View}.{i.Input.Name}"));
    }

    private static (Window Window, NumericUpDown Input, Source Source) Show()
    {
        var source = new Source();
        var input = new NumericUpDown { Minimum = 0, Maximum = 100, Increment = 5, FormatString = "0" };
        input.Bind(NumericUpDown.ValueProperty, new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.LostFocus,
        });
        NumericInput.SetCommitOnEnterOrSpin(input, true);

        var window = new Window { Content = new StackPanel { Children = { input, new Button { Name = "Other" } } } };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, input, source);
    }

    private static TextBox TextBoxOf(NumericUpDown input) => input.GetVisualDescendants().OfType<TextBox>().Single();

    private static void Type(Window window, NumericUpDown input, string text)
    {
        var box = TextBoxOf(input);
        box.Focus();
        box.SelectAll();
        window.KeyTextInput(text);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Press(Window window, PhysicalKey key)
    {
        window.KeyPressQwerty(key, RawInputModifiers.None);
        window.KeyReleaseQwerty(key, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private sealed partial class Source : ObservableObject
    {
        [ObservableProperty]
        private decimal? _value = 10;
    }
}
