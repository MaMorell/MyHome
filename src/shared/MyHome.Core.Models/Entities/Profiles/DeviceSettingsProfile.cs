using MyHome.Core.Models.Integrations.HeatPump;
using MyHome.Core.Models.Interfaces;

namespace MyHome.Core.Models.Entities.Profiles;

public class DeviceSettingsProfile : IEntity
{
    public Guid Id { get; set; }
    public int HeatOffsetBaseline { get; set; } = 0;
    public int ThermostatBathTemperatureBaseline { get; set; } = 23;
    public int LlvpGreeTemperatureBaseline { get; set; } = 11;
    public int LlvpHeroTemperatureBaseline { get; set; } = 21;
    public int DehumidifierTargetHumidityBaseline { get; set; } = 65;
    /// <summary>Total price (SEK/kWh) below which the price level is never above Normal.</summary>
    public decimal PriceNeverExpensiveBelow { get; set; } = 1.00m;
    /// <summary>Total price (SEK/kWh) above which the price level is never below Normal.</summary>
    public decimal PriceNeverCheapAbove { get; set; } = 1.20m;
    /// <summary>Hours of prices, starting at the price being levelled, that make up the average it is compared with.</summary>
    public int PriceAverageWindowHours { get; set; } = 8;
    public ComfortModeProfile ComfortModes { get; set; } = new ComfortModeProfile();
    public OpModeProfile OpModes { get; set; } = new OpModeProfile();
}

public class ComfortModeProfile : IDeviceProfile<ComfortMode>
{
    public ComfortMode VeryExpensive { get; set; } = ComfortMode.Economy;
    public ComfortMode Expensive { get; set; } = ComfortMode.Economy;
    public ComfortMode Normal { get; set; } = ComfortMode.Economy;
    public ComfortMode Cheap { get; set; } = ComfortMode.Normal;
    public ComfortMode VeryCheap { get; set; } = ComfortMode.Normal;
}

public class OpModeProfile : IDeviceProfile<OpMode>
{
    public decimal MaxPriceAutoMode { get; set; } = 0.8m;

    public OpMode VeryExpensive { get; set; } = OpMode.Manual;
    public OpMode Expensive { get; set; } = OpMode.Manual;
    public OpMode Normal { get; set; } = OpMode.Auto;
    public OpMode Cheap { get; set; } = OpMode.Auto;
    public OpMode VeryCheap { get; set; } = OpMode.Auto;
}