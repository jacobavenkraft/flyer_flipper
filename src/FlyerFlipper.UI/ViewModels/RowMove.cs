namespace FlyerFlipper.UI.ViewModels;

/// <summary>A row dragged to a new place in its list: where it was, and where it should end up, counted without it.</summary>
public sealed record RowMove(int From, int To);
