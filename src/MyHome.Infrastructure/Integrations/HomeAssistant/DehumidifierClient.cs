using MyHome.Core.Interfaces;

namespace MyHome.Infrastructure.Integrations.HomeAssistant;

public class DehumidifierClient(HomeAssistantHttpClient homeAssistantClient) : IDehumidifierClient
{
    private const string PowerEntityId = "switch.luftavfuktare_50l";
    private const string HumidifierEntityId = "humidifier.luftavfuktare_50l";

    public async Task SetTargetHumidityAsync(int targetHumidityPercent, CancellationToken cancellationToken = default)
    {
        await homeAssistantClient.CallServiceAsync(
            "humidifier",
            "set_humidity",
            new { entity_id = HumidifierEntityId, humidity = targetHumidityPercent },
            cancellationToken);
    }

    public async Task SetModeAsync(string mode, CancellationToken cancellationToken = default)
    {
        await homeAssistantClient.CallServiceAsync(
            "humidifier",
            "set_mode",
            new { entity_id = HumidifierEntityId, mode },
            cancellationToken);
    }
}
