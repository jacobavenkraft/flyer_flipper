namespace FlyerFlipper.UI.Processors;

/// <summary>The settings-control providers for the built-in processor types, for the composition root and tests.</summary>
public static class BuiltInProcessorControls
{
    public static IReadOnlyList<IProcessorControlProvider> Create() =>
    [
        new ChannelMapControlProvider(),
        new InvertControlProvider(),
        new GrayscaleControlProvider(),
        new FlipControlProvider(),
        new RotateControlProvider(),
        new WarpControlProvider(),
        new ResizeControlProvider(),
    ];
}
