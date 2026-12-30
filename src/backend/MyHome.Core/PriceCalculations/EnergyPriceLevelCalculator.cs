using MyHome.Core.Models.EnergySupplier;
using MyHome.Core.Models.EnergySupplier.Enums;
using MyHome.Core.Models.Entities.Profiles;

namespace MyHome.Core.PriceCalculations;

public static class EnergyPriceLevelCalculator
{
    private const decimal VeryCheapMaxRatio = 0.60m;
    private const decimal CheapMaxRatio = 0.90m;
    private const decimal ExpensiveMinRatio = 1.15m;
    private const decimal VeryExpensiveMinRatio = 1.40m;

    /// <summary>
    /// Returns copies of the prices, with each level set relative to the average of its own calendar day.
    /// </summary>
    public static IReadOnlyList<EnergyPrice> Calculate(IEnumerable<EnergyPrice> prices, DeviceSettingsProfile profile)
    {
        return prices
            .GroupBy(price => price.StartsAt.Date)
            .SelectMany(day =>
            {
                var average = day.Average(price => price.Total);
                return day.Select(price => price with { Level = GetLevel(price.Total, average, profile) });
            })
            .ToList();
    }

    private static EnergyPriceLevel GetLevel(decimal total, decimal dayAverage, DeviceSettingsProfile profile)
    {
        // A ratio is meaningless when the day average is zero or negative.
        var level = dayAverage <= 0 ? EnergyPriceLevel.Normal : GetRelativeLevel(total / dayAverage);

        if (total < profile.PriceNeverExpensiveBelow && level is EnergyPriceLevel.Expensive or EnergyPriceLevel.VeryExpensive)
        {
            return EnergyPriceLevel.Normal;
        }

        if (total > profile.PriceNeverCheapAbove && level is EnergyPriceLevel.Cheap or EnergyPriceLevel.VeryCheap)
        {
            return EnergyPriceLevel.Normal;
        }

        return level;
    }

    private static EnergyPriceLevel GetRelativeLevel(decimal ratio) => ratio switch
    {
        <= VeryCheapMaxRatio => EnergyPriceLevel.VeryCheap,
        <= CheapMaxRatio => EnergyPriceLevel.Cheap,
        < ExpensiveMinRatio => EnergyPriceLevel.Normal,
        < VeryExpensiveMinRatio => EnergyPriceLevel.Expensive,
        _ => EnergyPriceLevel.VeryExpensive
    };
}
