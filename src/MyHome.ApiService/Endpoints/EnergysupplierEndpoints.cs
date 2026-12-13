using Microsoft.AspNetCore.Mvc;
using MyHome.Core.Interfaces;
using MyHome.Core.Models.EnergySupplier;

namespace MyHome.ApiService.Endpoints;

public static class EnergysupplierEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("energysupplier/energyprice", async ([FromServices] IEnergySupplierClient energySupplierClient) =>
        {
            var prices = await energySupplierClient.GetEnergyPrices();

            return prices
                .Select(price => new EnergyConsumptionEntry { PriceDetails = price })
                .ToList();
        });

        app.MapGet("energysupplier/energyconsumption/{day}", async (
            [FromServices] IEnergySupplierClient energySupplierClient,
            [FromRoute] DateOnly day) =>
        {
            return await energySupplierClient.GetEnergyConsumption(day);
        });
    }
}