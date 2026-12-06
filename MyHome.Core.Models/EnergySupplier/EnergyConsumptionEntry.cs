namespace MyHome.Core.Models.EnergySupplier;

public record EnergyConsumptionEntry
{
    public required EnergyPrice PriceDetails { get; set; }
}
