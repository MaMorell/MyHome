using MyHome.Core.Models.Integrations.HeatPump;

namespace MyHome.Core.Models.PriceCalculations;

public sealed record DeviceTargets
{
    public required int HeatOffset { get; init; }
    public required ComfortMode ComfortMode { get; init; }
    public required OpMode OpMode { get; init; }
    public required int ThermostatBathTemperature { get; init; }
    public required int LlvpGreeTemperature { get; init; }
    public required int LlvpHeroTemperature { get; init; }
    public required int DehumidifierTargetHumidity { get; init; }
}
