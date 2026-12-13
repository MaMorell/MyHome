using MyHome.Core.Models.EnergySupplier;
using MyHome.Core.Models.Integrations.Thermostats;

namespace MyHome.Web.Services;

public sealed class EnergyDashboardClient(HttpClient httpClient)
{
    public async Task<IReadOnlyList<EnergyConsumptionEntry>> GetPricesAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<EnergyConsumptionEntry>>(
            "energysupplier/energyprice", cancellationToken) ??
        throw new InvalidOperationException("The energy price response was empty.");

    public async Task<IReadOnlyList<EnergyConsumptionHour>> GetConsumptionAsync(DateOnly day, CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<List<EnergyConsumptionHour>>(
            $"energysupplier/energyconsumption/{day:yyyy-MM-dd}", cancellationToken) ??
        throw new InvalidOperationException("The energy consumption response was empty.");

    public async Task<DeviceRuntime> GetBathOneRuntimeAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<DeviceRuntime>(
            "devices/thermostat-bath-one/runtime", cancellationToken) ??
        throw new InvalidOperationException("The device runtime response was empty.");
}
