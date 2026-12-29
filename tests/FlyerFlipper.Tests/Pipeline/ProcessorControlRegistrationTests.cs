using Avalonia.Headless.XUnit;
using FlyerFlipper.Core.Processors;
using FlyerFlipper.Tests.TestSupport;
using FlyerFlipper.UI.DependencyInjection;
using FlyerFlipper.UI.Processors;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace FlyerFlipper.Tests.Pipeline;

public class ProcessorControlRegistrationTests
{
    /// <summary>A type without a provider is silently missing from the Add menu, so catch it here.</summary>
    [Fact]
    public void AddFlyerFlipperUi_RegistersOneControlProviderForEveryBuiltInType()
    {
        using var services = CreateServices();

        var provided = services.GetServices<IProcessorControlProvider>().Select(p => p.TypeId);

        Assert.Equal(
            RegisteredProcessorTypes.Create().Select(t => t.TypeId).Order(StringComparer.Ordinal),
            provided.Order(StringComparer.Ordinal));
    }

    /// <summary>A service that a view model needs but nobody registered only shows when its control is made.</summary>
    [AvaloniaFact]
    public void EveryBuiltInType_GetsItsControl()
    {
        using var services = CreateServices();
        var providers = services.GetServices<IProcessorControlProvider>().ToDictionary(p => p.TypeId);

        foreach (var type in RegisteredProcessorTypes.Create())
        {
            using var step = type.CreateInstance();
            var control = providers[type.TypeId].CreateControl(step.Settings);

            var hasNoSettings = type.TypeId is ProcessorTypeIds.Invert or ProcessorTypeIds.Grayscale;
            Assert.Equal(hasNoSettings, control.DataContext is null);
            (control.DataContext as IDisposable)?.Dispose();
        }
    }

    private static ServiceProvider CreateServices() => new ServiceCollection()
        .AddFlyerFlipperUi()
        .AddSingleton(Mock.Of<ICurrentImagePalette>()) // the app's and the Imaging project's part
        .AddSingleton(Mock.Of<IFolderPalette>())
        .AddSingleton(Mock.Of<IPaletteDetector>())
        .BuildServiceProvider();
}
