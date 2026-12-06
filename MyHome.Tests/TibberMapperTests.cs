using MyHome.Core.Models.EnergySupplier.Enums;
using MyHome.Infrastructure.Extensions;
using Tibber.Sdk;

namespace MyHome.Tests;

public class TibberMapperTests
{
    [Fact]
    public void ToEnergyPrice_PreservesSupplierValues()
    {
        var price = new Price
        {
            StartsAt = "2026-12-06T12:15:00+01:00",
            Total = 1.25m,
            Level = PriceLevel.Expensive
        };

        var result = price.ToEnergyPrice();

        Assert.Equal(DateTimeOffset.Parse(price.StartsAt), result.StartsAt);
        Assert.Equal(1.25m, result.Total);
        Assert.Equal(EnergyPriceLevel.Expensive, result.Level);
    }

    [Fact]
    public void ToEnergyPrice_DefaultsMissingSupplierValues()
    {
        var price = new Price { StartsAt = "2026-12-06T12:15:00+01:00", Total = null, Level = null };

        var result = price.ToEnergyPrice();

        Assert.Equal(0m, result.Total);
        Assert.Equal(EnergyPriceLevel.Normal, result.Level);
    }
}
