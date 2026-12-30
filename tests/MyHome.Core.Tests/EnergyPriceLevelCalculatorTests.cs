using MyHome.Core.Models.EnergySupplier;
using MyHome.Core.Models.EnergySupplier.Enums;
using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core.PriceCalculations;
using static MyHome.Core.Models.EnergySupplier.Enums.EnergyPriceLevel;

namespace MyHome.Core.Tests;

public class EnergyPriceLevelCalculatorTests
{
    private static readonly DateTimeOffset Day = new(2026, 12, 30, 0, 0, 0, TimeSpan.FromHours(1));

    [Fact]
    public void Calculate_DayThatTibberLabelledVeryExpensive_IsLevelledAgainstItsOwnAverage()
    {
        var prices = CreateDay(Day,
            0.7004m, 0.637m, 0.652m, 0.6523m, 0.6942m, 0.7422m, 0.8171m, 0.9989m,
            1.2114m, 1.4435m, 1.4656m, 1.421m, 1.4631m, 1.5515m, 1.8008m, 1.9208m,
            1.9752m, 1.9862m, 2.0155m, 1.9515m, 1.8638m, 1.6274m, 1.547m, 1.3028m);

        var result = Calculate(prices);

        Assert.Equal(
            [
                VeryCheap, VeryCheap, VeryCheap, VeryCheap, VeryCheap, VeryCheap, Cheap, Cheap,
                Cheap, Normal, Normal, Normal, Normal, Normal, Expensive, VeryExpensive,
                VeryExpensive, VeryExpensive, VeryExpensive, VeryExpensive, Expensive, Expensive, Normal, Normal
            ],
            result);
        Assert.All(prices, price => Assert.Equal(Normal, price.Level));
    }

    [Fact]
    public void Calculate_RatioOnThreshold_UsesDocumentedBoundaries()
    {
        var result = Calculate(CreateDay(Day, 1.2m, 1.8m, 2.3m, 2.8m, 1.9m));

        Assert.Equal([VeryCheap, Cheap, Expensive, VeryExpensive, Normal], result);
    }

    [Theory]
    [InlineData(0.99, Normal)]
    [InlineData(1.00, VeryExpensive)]
    public void Calculate_PriceBelowLowerLimit_IsNeverAboveNormal(double total, EnergyPriceLevel expected)
    {
        var result = Calculate(CreateDay(Day, 0.1m, (decimal)total));

        Assert.Equal(expected, result[1]);
    }

    [Theory]
    [InlineData(2.51, Normal)]
    [InlineData(2.50, VeryCheap)]
    public void Calculate_PriceAboveUpperLimit_IsNeverBelowNormal(double total, EnergyPriceLevel expected)
    {
        var result = Calculate(CreateDay(Day, 10m, (decimal)total));

        Assert.Equal(expected, result[1]);
    }

    [Fact]
    public void Calculate_FlatDay_IsNormal()
    {
        var result = Calculate(CreateDay(Day, 1.5m, 1.5m, 1.5m));

        Assert.All(result, level => Assert.Equal(Normal, level));
    }

    [Theory]
    [InlineData(-1.0, 1.0)]
    [InlineData(-2.0, 0.5)]
    public void Calculate_DayAverageZeroOrLess_IsNormal(double first, double second)
    {
        var result = Calculate(CreateDay(Day, (decimal)first, (decimal)second));

        Assert.All(result, level => Assert.Equal(Normal, level));
    }

    [Fact]
    public void Calculate_MultipleDays_UsesEachDaysOwnAverage()
    {
        var result = Calculate([.. CreateDay(Day, 1.2m, 1.2m), .. CreateDay(Day.AddDays(1), 2.4m, 2.4m)]);

        Assert.All(result, level => Assert.Equal(Normal, level));
    }

    private static List<EnergyPriceLevel> Calculate(IEnumerable<EnergyPrice> prices) =>
        EnergyPriceLevelCalculator.Calculate(prices, new DeviceSettingsProfile())
            .Select(price => price.Level)
            .ToList();

    private static List<EnergyPrice> CreateDay(DateTimeOffset dayStart, params decimal[] totals) =>
        totals
            .Select((total, hour) => new EnergyPrice { Total = total, StartsAt = dayStart.AddHours(hour) })
            .ToList();
}
