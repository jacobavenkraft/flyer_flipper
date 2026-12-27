using FlyerFlipper.Tests.TestSupport;
using FlyerFlipper.UI.DependencyInjection;
using FlyerFlipper.UI.Processors;
using Microsoft.Extensions.DependencyInjection;

namespace FlyerFlipper.Tests.Pipeline;

public class ProcessorControlRegistrationTests
{
    /// <summary>A type without a provider is silently missing from the Add menu, so catch it here.</summary>
    [Fact]
    public void AddFlyerFlipperUi_RegistersOneControlProviderForEveryBuiltInType()
    {
        using var services = new ServiceCollection().AddFlyerFlipperUi().BuildServiceProvider();

        var provided = services.GetServices<IProcessorControlProvider>().Select(p => p.TypeId);

        Assert.Equal(
            RegisteredProcessorTypes.Create().Select(t => t.TypeId).Order(StringComparer.Ordinal),
            provided.Order(StringComparer.Ordinal));
    }
}
