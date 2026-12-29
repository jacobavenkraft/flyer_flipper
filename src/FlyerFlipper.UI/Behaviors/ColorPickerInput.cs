using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace FlyerFlipper.UI.Behaviors;

/// <summary>Attached properties for <see cref="ColorPicker"/>.</summary>
public static class ColorPickerInput
{
    /// <summary>
    /// Bind this instead of <see cref="ColorView.Color"/>. It follows the picker's colour, so a drag still shows live,
    /// except while someone types in one of the picker's number boxes: those change Color on every keystroke, and
    /// here the typed value waits for Enter, focus loss, a spin or the picker closing, as in our own number boxes
    /// (decision 15b). The picker itself shows the colour as it is typed.
    /// </summary>
    /// <remarks>
    /// The number boxes belong to Avalonia's template, so they are recognised by the events that reach the picker's
    /// flyout content. If a later template has no <see cref="NumericUpDown"/>, every change is simply followed at once.
    /// </remarks>
    public static readonly AttachedProperty<Color?> CommittedColorProperty =
        AvaloniaProperty.RegisterAttached<ColorPicker, Color?>(
            "CommittedColor", typeof(ColorPickerInput), defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    private static readonly AttachedProperty<Tracker?> TrackerProperty =
        AvaloniaProperty.RegisterAttached<ColorPicker, Tracker?>("Tracker", typeof(ColorPickerInput));

    static ColorPickerInput()
        => CommittedColorProperty.Changed.AddClassHandler<ColorPicker, Color?>(OnCommittedColorChanged);

    public static Color? GetCommittedColor(ColorPicker picker) => picker.GetValue(CommittedColorProperty);

    public static void SetCommittedColor(ColorPicker picker, Color? value) => picker.SetValue(CommittedColorProperty, value);

    private static void OnCommittedColorChanged(ColorPicker picker, AvaloniaPropertyChangedEventArgs<Color?> e)
    {
        var tracker = picker.GetValue(TrackerProperty);
        if (e.NewValue.GetValueOrDefault() is not { } color)
        {
            tracker?.Detach();
            picker.ClearValue(TrackerProperty);
            return;
        }

        if (tracker is null)
        {
            tracker = new Tracker(picker);
            picker.SetValue(TrackerProperty, tracker);
        }

        tracker.Show(color);
    }

    private sealed class Tracker
    {
        private readonly ColorPicker _picker;
        private FlyoutBase? _flyout;
        private Control? _content;
        private bool _isTyping;
        private bool _isShowing;

        public Tracker(ColorPicker picker)
        {
            _picker = picker;
            picker.ColorChanged += OnColorChanged;
            picker.TemplateApplied += OnTemplateApplied;
            FindFlyout(); // the template may already be there
        }

        public void Detach()
        {
            _picker.ColorChanged -= OnColorChanged;
            _picker.TemplateApplied -= OnTemplateApplied;
            SetFlyout(null);
        }

        /// <summary>Shows a colour that came from the binding.</summary>
        public void Show(Color color)
        {
            _isShowing = true;
            try
            {
                _picker.SetCurrentValue(ColorView.ColorProperty, color);
            }
            finally
            {
                _isShowing = false;
            }
        }

        private void Commit() => _picker.SetCurrentValue(CommittedColorProperty, _picker.Color);

        private void OnColorChanged(object? sender, ColorChangedEventArgs e)
        {
            if (!_isTyping && !_isShowing)
            {
                Commit();
            }
        }

        private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e) => FindFlyout();

        private void FindFlyout()
            => SetFlyout(_picker.GetVisualDescendants().OfType<DropDownButton>().FirstOrDefault()?.Flyout);

        private void SetFlyout(FlyoutBase? flyout)
        {
            if (ReferenceEquals(flyout, _flyout))
            {
                return;
            }

            if (_flyout is not null)
            {
                _flyout.Opened -= OnFlyoutOpened;
                _flyout.Closed -= OnFlyoutClosed;
                SetContent(null);
            }

            _flyout = flyout;
            if (flyout is not null)
            {
                flyout.Opened += OnFlyoutOpened;
                flyout.Closed += OnFlyoutClosed;
            }
        }

        private void OnFlyoutOpened(object? sender, EventArgs e) => SetContent((_flyout as Flyout)?.Content as Control);

        private void OnFlyoutClosed(object? sender, EventArgs e)
        {
            SetContent(null);
            Commit();
        }

        private void SetContent(Control? content)
        {
            if (_content is not null)
            {
                _content.RemoveHandler(InputElement.GotFocusEvent, OnGotFocus);
                _content.RemoveHandler(InputElement.LostFocusEvent, OnLostFocus);
                _content.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);
                _content.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
                _content.RemoveHandler(Spinner.SpinEvent, OnSpin);
            }

            _isTyping = false;
            _content = content;
            if (content is not null)
            {
                content.AddHandler(InputElement.GotFocusEvent, OnGotFocus, RoutingStrategies.Bubble, handledEventsToo: true);
                content.AddHandler(InputElement.LostFocusEvent, OnLostFocus, RoutingStrategies.Bubble, handledEventsToo: true);
                content.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
                content.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
                content.AddHandler(Spinner.SpinEvent, OnSpin, RoutingStrategies.Bubble, handledEventsToo: true);
            }
        }

        private void OnGotFocus(object? sender, GotFocusEventArgs e) => _isTyping = IsInNumberBox(e.Source);

        private void OnLostFocus(object? sender, RoutedEventArgs e)
        {
            _isTyping = false;
            Commit();
        }

        // Not everything in the picker takes the focus when clicked, so a number box can still have it during a
        // click elsewhere, which is not typing.
        private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            _isTyping = IsInNumberBox(e.Source);
            if (!_isTyping)
            {
                Commit();
            }
        }

        private void OnKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && IsInNumberBox(e.Source))
            {
                Commit();
            }
        }

        // Spin is raised before the value is stepped; commit once the step has been applied.
        private void OnSpin(object? sender, RoutedEventArgs e) => Dispatcher.UIThread.Post(Commit);

        private static bool IsInNumberBox(object? source)
            => (source as Visual)?.FindAncestorOfType<NumericUpDown>(includeSelf: true) is not null;
    }
}
