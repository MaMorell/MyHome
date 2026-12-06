using MyHome.Core.Models.EnergySupplier;
using MyHome.Core.PriceCalculations;
using Shouldly;

namespace MyHome.Core.Tests;

public class EnergyPriceCalculatorTests
{
    [Fact]
    public void GetForSpecificDate_ShouldReturnNextPriceWhenJustBeforeQuarterBoundary()
    {
        // Arrange – prices at 19:00, 19:15, 19:30, 19:45
        var baseTime = new DateTimeOffset(2026, 4, 28, 19, 0, 0, TimeSpan.FromHours(2));
        var prices = Enumerable.Range(0, 4)
            .Select(i => new EnergyPrice { StartsAt = baseTime.AddMinutes(i * 15) })
            .ToList();

        // Act – scheduler fires 1 second before 19:45
        var queryTime = baseTime.AddMinutes(45).AddSeconds(-1);
        var result = EnergyPriceCalculator.GetForSpecificDate(queryTime, prices);

        result.StartsAt.ShouldBe(baseTime.AddMinutes(45)); // rounds to 19:45, not 19:30
    }

    [Fact]
    public void GetForSpecificDate_ShouldReturnPriceForExactQuarterBoundary()
    {
        // Arrange – prices at 19:00, 19:15, 19:30, 19:45
        var baseTime = new DateTimeOffset(2026, 4, 28, 19, 0, 0, TimeSpan.FromHours(2));
        var prices = Enumerable.Range(0, 4)
            .Select(i => new EnergyPrice { StartsAt = baseTime.AddMinutes(i * 15) })
            .ToList();

        // Act – query fires exactly at 19:45
        var queryTime = baseTime.AddMinutes(45);
        var result = EnergyPriceCalculator.GetForSpecificDate(queryTime, prices);

        result.StartsAt.ShouldBe(baseTime.AddMinutes(45));
    }

    [Fact]
    public void GetForSpecificDate_ShouldFallbackToLatestAvailablePriceWhenRoundedSlotIsMissing()
    {
        // Arrange – price list ends at 23:45
        var baseTime = new DateTimeOffset(2026, 5, 10, 23, 0, 0, TimeSpan.FromHours(2));
        var prices = Enumerable.Range(0, 4)
            .Select(i => new EnergyPrice { StartsAt = baseTime.AddMinutes(i * 15) })
            .ToList();

        // Act – scheduler fires 1 second before midnight and rounds to 00:00
        var queryTime = baseTime.AddMinutes(60).AddSeconds(-1);
        var result = EnergyPriceCalculator.GetForSpecificDate(queryTime, prices);

        result.StartsAt.ShouldBe(baseTime.AddMinutes(45));
    }
}
