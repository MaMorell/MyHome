namespace MyHome.Core.Models.PriceCalculations;

public enum TimeOfDayPeriod
{
    Night,
    Day,
    Evening
}

/// <summary>What the latest automation run sent to the Hero heat pump and the bathroom floor heating, and why.</summary>
public sealed record AutomationStatus
{
    public required DateTimeOffset UpdatedAt { get; init; }
    public required int HeroBaseline { get; init; }
    public required int HeroTarget { get; init; }
    public required int BathBaseline { get; init; }
    public required int BathTarget { get; init; }
    /// <summary>The part of the bath target caused by the time of day. The rest of the difference is price or consumption.</summary>
    public required int BathTimeOfDayAdjustment { get; init; }
    public required TimeOfDayPeriod? BathTimeOfDayPeriod { get; init; }
    public required bool HighConsumption { get; init; }
    public required bool HeroFailed { get; init; }
    public required bool BathFailed { get; init; }
}
