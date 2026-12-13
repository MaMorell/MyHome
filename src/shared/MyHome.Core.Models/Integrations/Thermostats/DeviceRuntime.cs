using System.Text.Json.Serialization;

namespace MyHome.Core.Models.Integrations.Thermostats;

public sealed class DeviceRuntime
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public IReadOnlyList<DeviceRuntimeEntry> Entries { get; set; } = [];
}

public sealed class DeviceRuntimeEntry
{
    [JsonRequired]
    public DateTimeOffset Date { get; set; }

    [JsonRequired]
    public decimal TotalMinutes { get; set; }
}
