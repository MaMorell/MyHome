using System.Net;
using MyHome.Core.Models.Entities.Constants;
using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core.Models.PriceCalculations;

namespace MyHome.Web.Services;

public sealed class DeviceSettingsClient(HttpClient httpClient)
{
    public async Task<DeviceSettingsProfile> GetAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<DeviceSettingsProfile>(
            $"profiles/device-settings/{EntityIdConstants.DeviceSettingsId}", cancellationToken) ??
        throw new InvalidOperationException("The device settings profile response was empty.");

    public async Task SaveAsync(DeviceSettingsProfile profile, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PutAsJsonAsync(
            $"profiles/device-settings/{profile.Id}", profile, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<BaselineSaveResult> SaveBaselinesAsync(BaselineUpdate update, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PatchAsJsonAsync(
            $"profiles/device-settings/{EntityIdConstants.DeviceSettingsId}/baselines", update, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BaselineSaveResult>(cancellationToken) ??
            throw new InvalidOperationException("The save response was empty.");
    }

    /// <summary>Returns null until the automation has run since the API started.</summary>
    public async Task<AutomationStatus?> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync("automation/status", cancellationToken);
        response.EnsureSuccessStatusCode();
        return response.StatusCode == HttpStatusCode.NoContent
            ? null
            : await response.Content.ReadFromJsonAsync<AutomationStatus>(cancellationToken);
    }
}
