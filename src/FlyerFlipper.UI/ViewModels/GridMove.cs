namespace FlyerFlipper.UI.ViewModels;

/// <summary>
/// A keyboard move through the thumbnail grid (decision 34), named for the key that makes it. Arrows act the way
/// they point on screen in either layout; pages and First/Last follow the image order.
/// </summary>
public enum GridMove
{
    Left,
    Right,
    Up,
    Down,
    PageBack,
    PageForward,
    First,
    Last,
}
