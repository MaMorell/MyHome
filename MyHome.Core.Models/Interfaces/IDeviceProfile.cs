namespace MyHome.Core.Models.Interfaces;

public interface IDeviceProfile<T>
{
    T VeryExpensive { get; set; }
    T Expensive { get; set; }
    T Normal { get; set; }
    T Cheap { get; set; }
    T VeryCheap { get; set; }
}