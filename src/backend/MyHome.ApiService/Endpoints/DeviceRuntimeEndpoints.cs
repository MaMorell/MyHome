using MyHome.Core.Models.Integrations.Thermostats;
using MyHome.Infrastructure.Integrations.Thermostats;

namespace MyHome.ApiService.Endpoints;

public static class DeviceRuntimeEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("devices/thermostat-bath-one/runtime", async (
            EbecoConnectClient client, CancellationToken cancellationToken) =>
        {
            var to = DateOnly.FromDateTime(DateTime.Now);
            var from = new DateOnly(to.Year, to.Month, 1);
            var entries = await client.GetRuntimeAsync(from, to, cancellationToken);
            return new DeviceRuntime { From = from, To = to, Entries = entries };
        });
    }
}
