using MyHome.Core.Extensions;
using MyHome.Core.Models.EnergySupplier;

namespace MyHome.Core.PriceCalculations;

public static class EnergyPriceCalculator
{
    public static EnergyPrice GetForSpecificDate(DateTimeOffset date, IEnumerable<EnergyPrice> prices)
    {
        var dateRounded = date.RoundToNearestQuarter();
        var orderedPrices = prices.OrderBy(p => p.StartsAt).ToList();

        var result = orderedPrices.FirstOrDefault(p => p.StartsAt == dateRounded);
        if (result != null)
        {
            return result;
        }

        // If the rounded time points to a missing future slot, use the latest known slot.
        result = orderedPrices.LastOrDefault(p => p.StartsAt <= date);
        if (result != null)
        {
            return result;
        }

        throw new ArgumentException($"Price not found for {dateRounded:yyyy-MM-dd HH:mm}", nameof(date));
    }
}
