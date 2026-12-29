using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.ComponentModel;
using FlyerFlipper.Tests.Headless;
using FlyerFlipper.UI.Behaviors;

namespace FlyerFlipper.Tests.Behaviors;

/// <summary>These use Avalonia's real picker, whose template the behavior relies on.</summary>
public partial class ColorPickerInputTests
{
    private static readonly Color Start = Color.FromRgb(10, 20, 30);

    [AvaloniaFact]
    public void Typing_ShowsInThePicker_ButWaitsForEnter()
    {
        using var open = new OpenPicker();

        open.TypeRed("255");
        Assert.Equal(Color.FromRgb(255, 20, 30), open.Picker.Color);
        Assert.Equal(Start, open.Source.Color);

        open.Press(PhysicalKey.Enter);
        Assert.Equal(Color.FromRgb(255, 20, 30), open.Source.Color);
        Assert.Equal(1, open.Source.Changes);

        // Still in the box: typing on waits again.
        open.TypeRed("7");
        Assert.Equal(1, open.Source.Changes);
    }

    [AvaloniaFact]
    public void Tab_CommitsTheTypedValue()
    {
        using var open = new OpenPicker();

        open.TypeRed("255");
        open.Press(PhysicalKey.Tab);

        Assert.Equal(Color.FromRgb(255, 20, 30), open.Source.Color);
        Assert.Equal(1, open.Source.Changes);
    }

    [AvaloniaFact]
    public void ClosingThePicker_CommitsTheTypedValue()
    {
        using var open = new OpenPicker();

        open.TypeRed("255");
        open.Flyout.Hide();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(Color.FromRgb(255, 20, 30), open.Source.Color);
        Assert.Equal(1, open.Source.Changes);
    }

    [AvaloniaFact]
    public void ArrowKeys_CommitAtOnce()
    {
        using var open = new OpenPicker();
        open.Red.GetVisualDescendants().OfType<TextBox>().Single().Focus();

        open.Press(PhysicalKey.ArrowUp);
        Assert.Equal(Color.FromRgb(11, 20, 30), open.Source.Color);

        open.Press(PhysicalKey.ArrowUp);
        Assert.Equal(Color.FromRgb(12, 20, 30), open.Source.Color);
    }

    [AvaloniaFact]
    public void DraggingASlider_FollowsLive_EvenRightAfterTyping()
    {
        using var open = new OpenPicker();
        open.TypeRed("99");
        var slider = open.Content.GetVisualDescendants().OfType<Slider>().First(s => s.Name == "Component1Slider");
        var top = TopLevel.GetTopLevel(slider)!;
        Point At(double x) => slider.TranslatePoint(new Point(slider.Bounds.Width * x, slider.Bounds.Height / 2), top)!.Value;

        top.MouseMove(At(0.3));
        top.MouseDown(At(0.3), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        var seen = new List<byte> { open.Source.Color.R };
        foreach (var x in new[] { 0.5, 0.7, 0.9 })
        {
            top.MouseMove(At(x), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(open.Picker.Color, open.Source.Color);
            seen.Add(open.Source.Color.R);
        }

        top.MouseUp(At(0.9), MouseButton.Left);
        Assert.Equal(4, seen.Distinct().Count());
    }

    [AvaloniaFact]
    public void AColourFromTheSource_IsShown_AndReplacesATypedOne()
    {
        using var open = new OpenPicker();
        open.TypeRed("255");

        open.Source.Color = Colors.Lime;
        open.Flyout.Hide();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal((Colors.Lime, Colors.Lime), (open.Picker.Color, open.Source.Color));
    }

    [AvaloniaFact]
    public void ThePalettePanelsPickers_UseIt()
    {
        using var app = new AppHarness();
        var window = app.ShowWindow();
        app.PipelineList.AddOptions.Single(o => o.Name == "Palette remap").Command.Execute(null);
        Dispatcher.UIThread.RunJobs();

        var pickers = window.GetVisualDescendants().OfType<ColorPicker>().ToArray();
        Assert.NotEmpty(pickers);
        Assert.All(pickers, p => Assert.Equal(p.Color, ColorPickerInput.GetCommittedColor(p)));
    }

    /// <summary>A bound picker with its flyout open on the page with the number boxes.</summary>
    private sealed class OpenPicker : IDisposable
    {
        private readonly Window _window;

        public OpenPicker()
        {
            Picker = new ColorPicker { IsAlphaEnabled = false, IsAlphaVisible = false };
            Picker.Bind(ColorPickerInput.CommittedColorProperty, new Binding(nameof(ColorSource.Color)) { Source = Source });
            _window = new Window { Width = 900, Height = 800, Content = Picker };
            _window.Show();
            Dispatcher.UIThread.RunJobs();

            var button = Picker.GetVisualDescendants().OfType<DropDownButton>().Single();
            Flyout = (Flyout)button.Flyout!;
            Flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            Content = (Control)Flyout.Content!;
            var pages = Content.GetVisualDescendants().OfType<TabControl>().Single();
            pages.SelectedIndex = pages.ItemCount - 1;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal((Start, 0), (Picker.Color, Source.Changes));
        }

        public ColorSource Source { get; } = new();

        public ColorPicker Picker { get; }

        public Flyout Flyout { get; }

        public Control Content { get; }

        public NumericUpDown Red => Content.GetVisualDescendants().OfType<NumericUpDown>().Single(n => n.Name == "Component1NumericUpDown");

        public void TypeRed(string text)
        {
            var box = Red.GetVisualDescendants().OfType<TextBox>().Single();
            box.Focus();
            box.SelectAll();
            foreach (var c in text)
            {
                TopLevel.GetTopLevel(box)!.KeyTextInput(c.ToString());
                Dispatcher.UIThread.RunJobs();
            }
        }

        public void Press(PhysicalKey key)
        {
            var top = TopLevel.GetTopLevel(Content)!;
            top.KeyPressQwerty(key, RawInputModifiers.None);
            top.KeyReleaseQwerty(key, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
        }

        public void Dispose() => _window.Close();
    }

    private sealed partial class ColorSource : ObservableObject
    {
        [ObservableProperty]
        private Color _color = Start;

        public int Changes { get; private set; }

        partial void OnColorChanged(Color value) => Changes++;
    }
}
