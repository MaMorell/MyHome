using Microsoft.AspNetCore.Mvc;
using MyHome.Core.Interfaces;
using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core;

namespace MyHome.ApiService.Endpoints;

public static class DeviceSettingsEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/automation/status", ([FromServices] AutomationStatusStore statusStore) =>
            statusStore.Latest is { } status ? Results.Ok(status) : Results.NoContent());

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

            await repository.UpsertAsync(profile);
            await houseAutomationService.RunCurrentPeriodAutomationAsync(cancellationToken);
            return Results.NoContent();
        });
    }
}