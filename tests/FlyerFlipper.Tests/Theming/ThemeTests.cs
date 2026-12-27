using Avalonia.Styling;
using FlyerFlipper.Core.Appearance;
using FlyerFlipper.UI.Theming;

namespace FlyerFlipper.Tests.Theming;

public class ThemePreferenceTests
{
    [Fact]
    public void ItStartsAtSystem_AndRaisesChanged_OnlyForARealChange()
    {
        var preference = new ThemePreference();
        var changes = 0;
        preference.Changed += (_, _) => changes++;

        Assert.Equal(AppTheme.System, preference.Theme);

        preference.Set(AppTheme.Dark);
        preference.Set(AppTheme.Dark);
        Assert.Equal((AppTheme.Dark, 1), (preference.Theme, changes));

        preference.Set(AppTheme.Light);
        Assert.Equal((AppTheme.Light, 2), (preference.Theme, changes));
    }

    [Fact]
    public void AnUnknownValue_MeansSystem()
    {
        var preference = new ThemePreference();
        preference.Set(AppTheme.Dark);

        preference.Set((AppTheme)42);

        Assert.Equal(AppTheme.System, preference.Theme);
    }
}

public class ThemeApplierTests
{
    public static TheoryData<AppTheme, bool, string> Variants => new()
    {
        { AppTheme.System, true, "Default" }, // ask the OS
        { AppTheme.System, false, "Dark" },   // the OS has no answer (decision 18)
        { AppTheme.Light, true, "Light" },
        { AppTheme.Light, false, "Light" },
        { AppTheme.Dark, true, "Dark" },
        { AppTheme.Dark, false, "Dark" },
    };

    [Theory]
    [MemberData(nameof(Variants))]
    public void TheVariant_ForEachChoice(AppTheme theme, bool osReportsPreference, string expected)
        => Assert.Equal(expected, ThemeApplier.VariantFor(theme, osReportsPreference).Key.ToString());

    [Fact]
    public void ItApplies_OnCreation_AndOnEveryChange_UntilDisposed()
    {
        var preference = new ThemePreference();
        preference.Set(AppTheme.Light);
        var applied = new List<ThemeVariant>();

        var applier = new ThemeApplier(preference, applied.Add, operatingSystemReportsPreference: true);
        preference.Set(AppTheme.Dark);
        preference.Set(AppTheme.System);
        applier.Dispose();
        preference.Set(AppTheme.Light);

        Assert.Equal([ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.Default], applied);
    }
}
