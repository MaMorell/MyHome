using MyHome.Core.Interfaces;
using MyHome.Core.Models.EnergySupplier;

namespace MyHome.Core.Services;

public class EnergySupplierService(IEnergySupplierRepository energyRepository)
{
    private readonly IEnergySupplierRepository _energyRepository = energyRepository;

    public async Task<IEnumerable<EnergyConsumptionEntry>> GetFutureEnergyPrices()
    {
        var prices = await _energyRepository.GetEnergyPrices();

        return prices
            .Select(price => new EnergyConsumptionEntry { PriceDetails = price })
            .ToList();
    }

    public async Task<IReadOnlyList<EnergyConsumptionHour>> GetHourlyConsumptionAsync(DateOnly day) =>
        (await _energyRepository.GetEnergyConsumption(day)).ToList();
}
