namespace MyHome.Core.Interfaces;

public interface IDehumidifierClient
{
    Task SetTargetHumidityAsync(int targetHumidityPercent, CancellationToken cancellationToken = default);
    Task SetModeAsync(string mode, CancellationToken cancellationToken = default);
}
