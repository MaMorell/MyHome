namespace MyHome.Core.Interfaces;

/// <summary>
/// Reads current energy consumption measurements.
/// </summary>
public interface IEnergyConsumptionClient
{
    Task<decimal> GetAccumulatedConsumptionCurrentHourAsync(
        CancellationToken cancellationToken = default);
}
