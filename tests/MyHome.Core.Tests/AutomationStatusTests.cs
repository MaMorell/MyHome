using MyHome.Core.Models.EnergySupplier;
using MyHome.Core.Models.EnergySupplier.Enums;
using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core.Models.PriceCalculations;
using MyHome.Core.PriceCalculations;

namespace MyHome.Core.Tests;

public class AutomationStatusTests
{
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
