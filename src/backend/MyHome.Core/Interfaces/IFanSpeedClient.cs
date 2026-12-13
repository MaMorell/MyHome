namespace MyHome.Core.Interfaces;

public interface IFanSpeedClient
{
    Task SetFanSpeedAsync(int speed, CancellationToken cancellationToken = default);
}
