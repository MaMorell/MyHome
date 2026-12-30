namespace MyHome.Core.Models.Entities.Profiles;

/// <summary>Allowed ranges for the baselines that can be changed from the start page.</summary>
public static class BaselineLimits
{
    public const int HeroTemperatureMin = 16;
    public const int HeroTemperatureMax = 26;
    public const int BathTemperatureMin = 18;
    public const int BathTemperatureMax = 28;
}

/// <summary>A partial update of the device settings. A null value leaves that baseline unchanged.</summary>
public sealed record BaselineUpdate(int? LlvpHeroTemperatureBaseline, int? ThermostatBathTemperatureBaseline)
{
    public bool IsValid() =>
        (LlvpHeroTemperatureBaseline is not null || ThermostatBathTemperatureBaseline is not null) &&
        LlvpHeroTemperatureBaseline is null or (>= BaselineLimits.HeroTemperatureMin and <= BaselineLimits.HeroTemperatureMax) &&
        ThermostatBathTemperatureBaseline is null or (>= BaselineLimits.BathTemperatureMin and <= BaselineLimits.BathTemperatureMax);

    public void ApplyTo(DeviceSettingsProfile profile)
    {
        profile.LlvpHeroTemperatureBaseline = LlvpHeroTemperatureBaseline ?? profile.LlvpHeroTemperatureBaseline;
        profile.ThermostatBathTemperatureBaseline = ThermostatBathTemperatureBaseline ?? profile.ThermostatBathTemperatureBaseline;
    }
}

/// <summary>Result of saving baselines. <see cref="Applied"/> is false when a changed device could not be updated.</summary>
public sealed record BaselineSaveResult(bool Applied);
