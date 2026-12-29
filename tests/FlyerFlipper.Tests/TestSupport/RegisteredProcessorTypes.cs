using FlyerFlipper.Core.Pipeline;
using FlyerFlipper.Imaging.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace FlyerFlipper.Tests.TestSupport;

/// <summary>The processor types as the app registers them.</summary>
internal static class RegisteredProcessorTypes
{
    /// <summary>New type objects, in registration (Add menu) order.</summary>
    public static IReadOnlyList<IProcessorType> Create()
    {
        // Not disposed: the types get their processors' services from it for as long as they are used.
        var services = new ServiceCollection().AddFlyerFlipperImaging().BuildServiceProvider();
        return [.. services.GetServices<IProcessorType>()];
    }
}
