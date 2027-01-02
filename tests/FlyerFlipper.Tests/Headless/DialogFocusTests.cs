using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using FlyerFlipper.UI.Dialogs;
using FlyerFlipper.UI.Views;

namespace FlyerFlipper.Tests.Headless;

/// <summary>
/// A dialog must take the focus as it opens. Opened from the menu, the focus is otherwise still in the main window, where
/// Tab moves it and Escape doesn't reach the dialog.
/// </summary>
public class DialogFocusTests
{
    [AvaloniaTheory]
    [InlineData("export")]
    [InlineData("choice")]
    [InlineData("preset")]
    public void ADialog_TakesTheFocus_AndTabStaysInIt(string kind)
    {
        var behind = new TextBox();
        var owner = new Window { Width = 800, Height = 600, Content = new StackPanel { Children = { behind, new Button() } } };
        owner.Show();
        behind.Focus();
        Assert.True(behind.IsFocused);

        Window dialog = kind switch
        {
            "export" => new ExportDialogWindow(),
            "choice" => new ChoiceDialogWindow(new ChoiceRequest("Title", "Message", ["Yes", "No"], 1)),
            _ => new PresetNameDialogWindow("Name"),
        };
        _ = dialog.ShowDialog(owner);
        Dispatcher.UIThread.RunJobs();
        AssertFocusIsIn(dialog);

        foreach (var modifiers in new[] { RawInputModifiers.None, RawInputModifiers.Shift })
        {
            for (var i = 0; i < 8; i++)
            {
                dialog.KeyPressQwerty(PhysicalKey.Tab, modifiers);
                Dispatcher.UIThread.RunJobs();
                AssertFocusIsIn(dialog);
            }
        }

        dialog.Close();
        owner.Close();
    }

    private static void AssertFocusIsIn(Window dialog)
        => Assert.Same(dialog, TopLevel.GetTopLevel(Assert.IsAssignableFrom<Control>(dialog.FocusManager!.GetFocusedElement())));
}
