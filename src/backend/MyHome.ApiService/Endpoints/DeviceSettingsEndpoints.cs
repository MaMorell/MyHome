using Microsoft.AspNetCore.Mvc;
using MyHome.Core.Interfaces;
using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core;

namespace MyHome.ApiService.Endpoints;

public static class DeviceSettingsEndpoints
{
    // Keeps a partial update from writing back values that another request has just replaced.
    private static readonly SemaphoreSlim WriteLock = new(1, 1);

    public static void Map(WebApplication app)
    {
        app.MapGet("/automation/status", ([FromServices] AutomationStatusStore statusStore) =>
            statusStore.Latest is { } status ? Results.Ok(status) : Results.NoContent());

        app.MapPatch("/profiles/device-settings/{id}/baselines", async (
            [FromServices] IRepository<DeviceSettingsProfile> repository,
            [FromServices] HouseAutomationCoordinator houseAutomationService,
            [FromServices] ILogger<HouseAutomationCoordinator> logger,
            Guid id,
            [FromBody] BaselineUpdate update) =>
        {
            if (!update.IsValid())
            {
                return Results.BadRequest("A baseline is missing or out of range");
            }

            await WriteLock.WaitAsync();
            try
            {
                var profile = await repository.GetByIdAsync(id);
                update.ApplyTo(profile);
                await repository.UpsertAsync(profile);
            }
            finally
            {
                WriteLock.Release();
            }

            // The change is saved from here on, so a failure to apply it must not be reported as a failed save.
            try
            {
                // Not tied to the request, so a disconnecting client doesn't leave the devices half updated.
                var status = await houseAutomationService.RunCurrentPeriodAutomationAsync(CancellationToken.None);
                var failed = (update.LlvpHeroTemperatureBaseline is not null && status.HeroFailed) ||
                    (update.ThermostatBathTemperatureBaseline is not null && status.BathFailed);
                return Results.Ok(new BaselineSaveResult(!failed));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Saved the baselines but could not apply them");
                return Results.Ok(new BaselineSaveResult(false));
            }
        });

        app.MapGet("/profiles/device-settings/{id}", async (
            [FromServices] IRepository<DeviceSettingsProfile> repository,
            Guid id) =>
        {
            return await repository.GetByIdAsync(id);
        });

        app.MapPut("/profiles/device-settings/{id}", async (
            [FromServices] IRepository<DeviceSettingsProfile> repository,
            [FromServices] HouseAutomationCoordinator houseAutomationService,
            Guid id,
            [FromBody] DeviceSettingsProfile profile,
            CancellationToken cancellationToken) =>
        {
            if (id != profile.Id)
            {
                return Results.BadRequest("ID in URL must match ID in body");
            }

            await WriteLock.WaitAsync(cancellationToken);
            try
            {
                await repository.UpsertAsync(profile);
            }
            finally
            {
                WriteLock.Release();
            }

            await houseAutomationService.RunCurrentPeriodAutomationAsync(cancellationToken);
            return Results.NoContent();
        });
    }
}