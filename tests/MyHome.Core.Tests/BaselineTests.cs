using MyHome.Core.Models.EnergySupplier;
using MyHome.Core.Models.EnergySupplier.Enums;
using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core.Models.PriceCalculations;
using MyHome.Core.PriceCalculations;

namespace MyHome.Core.Tests;

public class BaselineTests
{
    [Theory]
    [InlineData(21, null, true)]
    [InlineData(null, 28, true)]
    [InlineData(null, null, false)]
    [InlineData(15, null, false)]
    [InlineData(27, null, false)]
    [InlineData(null, 17, false)]
    [InlineData(21, 29, false)]
    public void UpdateIsValidOnlyWithinRanges(int? hero, int? bath, bool expected) =>
        Assert.Equal(expected, new BaselineUpdate(hero, bath).IsValid());

    [Fact]
    public void UpdateLeavesOtherSettingsUnchanged()
    {
        var profile = new DeviceSettingsProfile { ThermostatBathTemperatureBaseline = 25, LlvpGreeTemperatureBaseline = 13 };

        new BaselineUpdate(19, null).ApplyTo(profile);

        Assert.Equal(19, profile.LlvpHeroTemperatureBaseline);
        Assert.Equal(25, profile.ThermostatBathTemperatureBaseline);
        Assert.Equal(13, profile.LlvpGreeTemperatureBaseline);
    }

    // 2026-03-04 is a Wednesday. Expensive electricity lowers the bath by 2 and the heat pump by 1.
    [Theory]
    [InlineData(2, -4, TimeOfDayPeriod.Night)]
    [InlineData(8, 0, null)]
    [InlineData(12, -2, TimeOfDayPeriod.Day)]
    [InlineData(22, -2, TimeOfDayPeriod.Evening)]
    public void StatusSeparatesTimeOfDayFromPrice(int hour, int adjustment, TimeOfDayPeriod? period)
    {
        var at = new DateTimeOffset(2026, 3, 4, hour, 0, 0, TimeSpan.FromHours(1));
        var profile = new DeviceSettingsProfile();
        var price = new EnergyPrice { StartsAt = at, Total = 2, Level = EnergyPriceLevel.Expensive };
        var targets = DeviceTargetsPlanner.Create(price, [price], profile, at);

        var status = AutomationStatusFactory.Create(targets, price.Level, profile, at, false, false, false);

        Assert.Equal(adjustment, status.BathTimeOfDayAdjustment);
        Assert.Equal(period, status.BathTimeOfDayPeriod);
        Assert.Equal(-2, status.BathTarget - status.BathBaseline - status.BathTimeOfDayAdjustment);
        Assert.Equal(-1, status.HeroTarget - status.HeroBaseline);
    }

    [Fact]
    public void StatusDoesNotBlameTimeOfDayDuringHighConsumption()
    {
        var at = new DateTimeOffset(2026, 3, 4, 12, 0, 0, TimeSpan.FromHours(1));
        var profile = new DeviceSettingsProfile();
        var targets = DeviceTargetsFactory.CreateFromLevel(EnergyPriceLevel.VeryExpensive, profile);

        var status = AutomationStatusFactory.Create(targets, EnergyPriceLevel.Cheap, profile, at, true, false, false);

        Assert.Equal(0, status.BathTimeOfDayAdjustment);
        Assert.Null(status.BathTimeOfDayPeriod);
        Assert.True(status.HighConsumption);
    }
}
