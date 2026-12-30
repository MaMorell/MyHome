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
    /// Returns copies of the prices, with each level set relative to the average of the prices in the window
    /// starting at that price. The window is shorter when fewer future prices are known.
    /// </summary>
    public static IReadOnlyList<EnergyPrice> Calculate(IEnumerable<EnergyPrice> prices, DeviceSettingsProfile profile)
    {
        var allPrices = prices.ToList();
        // At least one hour, so the window always contains the price itself.
        var window = TimeSpan.FromHours(Math.Clamp(profile.PriceAverageWindowHours, 1, 48));

        return allPrices
            .Select(price =>
            {
                var average = allPrices
                    .Where(other => other.StartsAt >= price.StartsAt && other.StartsAt < price.StartsAt + window)
                    .Average(other => other.Total);
                return price with { Level = GetLevel(price.Total, average, profile) };
            })
            .ToList();
    }

    private static EnergyPriceLevel GetLevel(decimal total, decimal windowAverage, DeviceSettingsProfile profile)
    {
        // A ratio is meaningless when the average is zero or negative.
        var level = windowAverage <= 0 ? EnergyPriceLevel.Normal : GetRelativeLevel(total / windowAverage);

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
