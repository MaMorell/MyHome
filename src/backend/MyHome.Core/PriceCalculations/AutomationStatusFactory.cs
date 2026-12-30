using MyHome.Core.Extensions;
using MyHome.Core.Models.EnergySupplier.Enums;
using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core.Models.PriceCalculations;

namespace MyHome.Core.PriceCalculations;

public static class AutomationStatusFactory
{
    public static AutomationStatus Create(
        DeviceTargets targets,
        EnergyPriceLevel priceLevel,
        DeviceSettingsProfile profile,
        DateTimeOffset at,
        bool highConsumption,
        bool heroFailed,
        bool bathFailed)
    {
        // Demand charge mitigation replaces the planned targets, so no time of day adjustment applies then.
        var timeOfDayAdjustment = highConsumption
            ? 0
            : targets.ThermostatBathTemperature -
                DeviceTargetsFactory.CreateFromLevel(priceLevel, profile).ThermostatBathTemperature;

        var localTime = at.DateTime;
        TimeOfDayPeriod? period = timeOfDayAdjustment == 0 ? null
            : localTime.IsMidNight() ? TimeOfDayPeriod.Night
            : localTime.IsEvening() ? TimeOfDayPeriod.Evening
            : TimeOfDayPeriod.Day;

        return new AutomationStatus
        {
            UpdatedAt = at,
            HeroBaseline = profile.LlvpHeroTemperatureBaseline,
            HeroTarget = targets.LlvpHeroTemperature,
            BathBaseline = profile.ThermostatBathTemperatureBaseline,
            BathTarget = targets.ThermostatBathTemperature,
            BathTimeOfDayAdjustment = timeOfDayAdjustment,
            BathTimeOfDayPeriod = period,
            HighConsumption = highConsumption,
            HeroFailed = heroFailed,
            BathFailed = bathFailed
        };
    }
}
