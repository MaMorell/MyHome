using MyHome.Core.Models.PriceCalculations;

namespace MyHome.Core;

public sealed class AutomationStatusStore
{
    public AutomationStatus? Latest { get; set; }
}
