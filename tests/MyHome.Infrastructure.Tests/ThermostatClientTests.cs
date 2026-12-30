using MyHome.Infrastructure.Integrations.HomeAssistant;
using System.Net;
using System.Text.Json;

namespace MyHome.Infrastructure.Tests;

public class ThermostatClientTests
{
    [Fact]
    public async Task SetFanSpeedAsync_SendsFanModeNameExpectedByHomeAssistant()
    {
        var handler = new RecordingHandler();
        using var httpClient = new HttpClient(handler) { BaseAddress = new Uri("http://home-assistant.test/") };
        var client = new ThermostatClient(new HomeAssistantHttpClient(httpClient), "climate.test");

        await client.SetFanSpeedAsync(4);

        using var payload = JsonDocument.Parse(handler.Body!);
        Assert.Equal("speed_4", payload.RootElement.GetProperty("fan_mode").GetString());
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}
