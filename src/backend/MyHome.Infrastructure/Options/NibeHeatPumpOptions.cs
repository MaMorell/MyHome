namespace MyHome.Infrastructure.Options;

public class NibeHeatPumpOptions
{
    public required string MqttHost { get; init; }
    public int MqttPort { get; init; } = 1883;
}