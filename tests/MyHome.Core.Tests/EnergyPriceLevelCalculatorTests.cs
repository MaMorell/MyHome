using MyHome.Core.Models.EnergySupplier;
using MyHome.Core.Models.EnergySupplier.Enums;
using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core.PriceCalculations;
using static MyHome.Core.Models.EnergySupplier.Enums.EnergyPriceLevel;

namespace MyHome.Core.Tests;

public class EnergyPriceLevelCalculatorTests
{
    private static readonly DateTimeOffset Day = new(2026, 12, 30, 0, 0, 0, TimeSpan.FromHours(1));

    [Theory]
    [InlineData(60, VeryCheap)]
    [InlineData(90, Cheap)]
    [InlineData(100, Normal)]
    [InlineData(115, Expensive)]
    [InlineData(140, VeryExpensive)]
    public void Calculate_RatioOnThreshold_UsesDocumentedBoundaries(int percentOfAverage, EnergyPriceLevel expected)
    {
        var profile = new DeviceSettingsProfile { PriceNeverExpensiveBelow = 0m, PriceNeverCheapAbove = 10m };
        var total = percentOfAverage / 100m;

        var result = Calculate(CreateHourly(Day, total, 2m - total), profile);

        Assert.Equal(expected, result[0]);
    }

    [Theory]
    [InlineData(99, Normal)]
    [InlineData(100, VeryExpensive)]
    public void Calculate_PriceBelowLowerLimit_IsNeverAboveNormal(int ore, EnergyPriceLevel expected)
    {
        var result = Calculate(CreateHourly(Day, ore / 100m, 0.1m));

        Assert.Equal(expected, result[0]);
    }

    [Theory]
    [InlineData(121, Normal)]
    [InlineData(120, VeryCheap)]
    public void Calculate_PriceAboveUpperLimit_IsNeverBelowNormal(int ore, EnergyPriceLevel expected)
    {
        var result = Calculate(CreateHourly(Day, ore / 100m, 10m));

        Assert.Equal(expected, result[0]);
    }

    [Theory]
    [InlineData(7, VeryCheap)]
    [InlineData(8, Normal)]
    public void Calculate_DefaultWindow_CoversTheNextEightHours(int expensiveHour, EnergyPriceLevel expected)
    {
        var totals = Enumerable.Repeat(1m, 9).ToArray();
        totals[expensiveHour] = 9m;
        var prices = CreateHourly(Day, totals);

        var result = Calculate(prices);

        Assert.Equal(expected, result[0]);
        Assert.All(prices, price => Assert.Equal(Normal, price.Level));
    }

    [Theory]
    [InlineData(2, Normal)]
    [InlineData(3, VeryCheap)]
    public void Calculate_ConfiguredWindow_LimitsTheAveragedPrices(int windowHours, EnergyPriceLevel expected)
    {
        var profile = new DeviceSettingsProfile { PriceAverageWindowHours = windowHours };

        var result = Calculate(CreateHourly(Day, 1m, 1m, 10m), profile);

        Assert.Equal(expected, result[0]);
    }

    [Fact]
    public void Calculate_WindowSpanningMidnight_IncludesNextDayPrices()
    {
        var result = Calculate(CreateHourly(Day.AddHours(22), 1m, 1m, 3m, 3m));

        Assert.Equal(VeryCheap, result[0]);
    }

    [Fact]
    public void Calculate_EarlierPrices_AreNotAveraged()
    {
        var result = Calculate(CreateHourly(Day, 0.1m, 5m));

        Assert.Equal(Normal, result[1]);
    }

    [Theory]
    [InlineData(-1.0, 1.0)]
    [InlineData(-2.0, 0.5)]
    public void Calculate_WindowAverageZeroOrLess_IsNormal(double first, double second)
    {
        var result = Calculate(CreateHourly(Day, (decimal)first, (decimal)second));

        Assert.Equal(Normal, result[0]);
    }

    private static List<EnergyPriceLevel> Calculate(
        IEnumerable<EnergyPrice> prices,
        DeviceSettingsProfile? profile = null) =>
        EnergyPriceLevelCalculator.Calculate(prices, profile ?? new DeviceSettingsProfile())
            .Select(price => price.Level)
            .ToList();

    private static List<EnergyPrice> CreateHourly(DateTimeOffset start, params decimal[] totals) =>
        totals
            .Select((total, hour) => new EnergyPrice { Total = total, StartsAt = start.AddHours(hour) })
            .ToList();
}
