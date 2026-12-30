using MyHome.Core.Models.EnergySupplier;
using Tibber.Sdk;

namespace MyHome.Infrastructure.Extensions;

public static class TibberMapper
{
    public static ICollection<EnergyPrice> ToEnergyPrices(this IEnumerable<Price> prices)
    {
        return prices
            .Select(price => price.ToEnergyPrice())
            .ToList();
    }

    public static EnergyPrice ToEnergyPrice(this Price price)
    {
        return new EnergyPrice
        {
            Total = price.Total ?? 0,
            StartsAt = DateTimeOffset.Parse(price.StartsAt)
        };
    }

    public static ICollection<EnergyConsumptionHour> ToEnergyConsumptionHours(this IEnumerable<ConsumptionEntry> entries)
    {
        return entries
            .Where(entry => entry.From.HasValue)
            .Select(entry => new EnergyConsumptionHour
            {
                StartsAt = entry.From!.Value,
                ConsumptionKWh = entry.Consumption ?? 0
            })
            .ToList();
    }
}
