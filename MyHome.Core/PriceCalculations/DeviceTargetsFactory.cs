using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core.Models.Interfaces;
using MyHome.Core.Models.PriceCalculations;
using EnergyPriceLevel = MyHome.Core.Models.EnergySupplier.Enums.EnergyPriceLevel;

namespace MyHome.Core.PriceCalculations;

public class DeviceTargetsFactory
{
    public static DeviceTargets CreateFromLevel(EnergyPriceLevel priceLevel, DeviceSettingsProfile profile)
    {
        var delta = priceLevel switch
        {
            EnergyPriceLevel.VeryCheap => 2,
            EnergyPriceLevel.Cheap => 1,
            EnergyPriceLevel.Expensive => -1,
            EnergyPriceLevel.VeryExpensive => -2,
            _ => 0
        };

        return new DeviceTargets
        {
            HeatOffset = profile.HeatOffsetBaseline,
            ComfortMode = GetMode(priceLevel, profile.ComfortModes),
            OpMode = GetMode(priceLevel, profile.OpModes),
            ThermostatBathZeroTemperature = profile.ThermostatBathZeroTemperatureBaseline + (delta * 2),
            ThermostatBathOneTemperature = profile.ThermostatBathOneTemperatureBaseline + (delta * 2),
            LlvpGreeTemperature = profile.LlvpGreeTemperatureBaseline + delta,
            LlvpHeroTemperature = profile.LlvpHeroTemperatureBaseline + delta,
            DehumidifierTargetHumidity = profile.DehumidifierTargetHumidityBaseline - (delta * 2)
        };
    }

    private static T GetMode<T>(EnergyPriceLevel priceLevel, IDeviceProfile<T> profile) => priceLevel switch
    {
        EnergyPriceLevel.VeryCheap => profile.VeryCheap,
        EnergyPriceLevel.Cheap => profile.Cheap,
        EnergyPriceLevel.Normal => profile.Normal,
        EnergyPriceLevel.Expensive => profile.Expensive,
        EnergyPriceLevel.VeryExpensive => profile.VeryExpensive,
        _ => profile.Normal
    };
}
