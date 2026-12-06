using Moq;
using MyHome.Core.Interfaces;
using MyHome.Core.Models.EnergySupplier;
using MyHome.Core.Models.EnergySupplier.Enums;
using MyHome.Core.Services;

namespace MyHome.Core.Tests;

public class EnergySupplierServiceTests
{
    [Fact]
    public async Task GetFutureEnergyPrices_ReturnsSupplierPrices()
    {
        var price = new EnergyPrice
        {
            StartsAt = new DateTimeOffset(2026, 12, 6, 12, 15, 0, TimeSpan.FromHours(1)),
            Total = 1.25m,
            Level = EnergyPriceLevel.VeryExpensive
        };
        var repository = new Mock<IEnergySupplierRepository>();
        repository.Setup(r => r.GetEnergyPrices()).ReturnsAsync([price]);

        var result = await new EnergySupplierService(repository.Object).GetFutureEnergyPrices();

        Assert.Equal(price, Assert.Single(result).PriceDetails);
    }
}
