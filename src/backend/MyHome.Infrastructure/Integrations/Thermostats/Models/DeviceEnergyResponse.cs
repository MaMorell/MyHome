using MyHome.Core.Models.Integrations.Thermostats;
using System.Text.Json.Serialization;

namespace MyHome.Infrastructure.Integrations.Thermostats.Models;

public sealed class DeviceEnergyResponse
{
    [JsonRequired]
    public List<DeviceRuntimeEntry>? Result { get; set; }

    [JsonRequired]
    public bool Success { get; set; }
}
