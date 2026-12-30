using Microsoft.AspNetCore.Mvc;
using MyHome.Core.Exceptions;
using MyHome.Core.Interfaces;
using MyHome.Core.Models.EnergySupplier;
using MyHome.Core.Models.Entities.Constants;
using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core.PriceCalculations;

namespace MyHome.ApiService.Endpoints;

public static class EnergysupplierEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("energysupplier/energyprice", async (
            [FromServices] IEnergySupplierClient energySupplierClient,
            [FromServices] IRepository<DeviceSettingsProfile> deviceSettingsRepository) =>
        {
            var profile = await deviceSettingsRepository.GetByIdAsync(EntityIdConstants.DeviceSettingsId)
                ?? throw new EntityNotFoundException(EntityIdConstants.DeviceSettingsId);
            var prices = await energySupplierClient.GetEnergyPrices();

            return EnergyPriceLevelCalculator.Calculate(prices, profile)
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