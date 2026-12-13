using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MyHome.Core.Interfaces;
using MyHome.Core.Models.Audit;
using MyHome.Core.Models.EnergySupplier;
using MyHome.Core.Models.EnergySupplier.Enums;
using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core.Models.Integrations.HeatPump;
using MyHome.Core.PriceCalculations;
using MyHome.Core.Services;

namespace MyHome.Core.Tests;

public class AutomationPreviewTests
{
    private static readonly DateTimeOffset MondayMidday = new(2026, 1, 5, 11, 1, 0, TimeSpan.FromHours(1));

    [Fact]
    public async Task AutomationAppliesSharedFloorHeatTargetToBothBaths()
    {
        var price = new EnergyPrice
        {
            StartsAt = DateTimeOffset.Now.AddMinutes(-15),
            Total = 0.1m,
            Level = EnergyPriceLevel.Normal
        };
        var energySupplier = new Mock<IEnergySupplierClient>();
        energySupplier.Setup(client => client.GetEnergyPrices())
            .ReturnsAsync(new List<EnergyPrice> { price });
        var repository = new Mock<IRepository<DeviceSettingsProfile>>();
        repository.Setup(repo => repo.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(new DeviceSettingsProfile { ThermostatBathTemperatureBaseline = 26 });
        var bathZero = new Mock<IThermostatClient>();
        var bathOne = new Mock<IThermostatClient>();
        int? appliedTemperature = null;
        bathZero.Setup(client => client.UpdateSetTemperatureAsync(It.IsAny<int>()))
            .Callback<int>(temperature => appliedTemperature = temperature)
            .Returns(Task.CompletedTask);
        var service = new HouseAutomationService(
            energySupplier.Object,
            Mock.Of<IHeatPumpClient>(),
            Mock.Of<IDehumidifierClient>(),
            bathOne.Object,
            bathZero.Object,
            Mock.Of<IThermostatClient>(),
            Mock.Of<IThermostatClient>(),
            repository.Object,
            Mock.Of<IEnergyConsumptionClient>(),
            Mock.Of<IRepository<AuditEvent>>(),
            NullLogger<HouseAutomationService>.Instance);

        await service.RunCurrentPeriodAutomationAsync();

        Assert.NotNull(appliedTemperature);
        Assert.Contains(appliedTemperature.Value, new[] { 22, 24, 26 });
        bathZero.Verify(client => client.UpdateSetTemperatureAsync(appliedTemperature.Value), Times.Once);
        bathOne.Verify(client => client.UpdateSetTemperatureAsync(appliedTemperature.Value), Times.Once);
    }

    [Theory]
    [InlineData(2026, 11, 6, 0, 0, 0, 1, OpMode.Manual)]
    [InlineData(2026, 11, 19, 23, 59, 59, 1, OpMode.Manual)]
    [InlineData(2026, 11, 20, 0, 0, 0, 1, OpMode.Auto)]
    [InlineData(2026, 11, 20, 1, 59, 59, 1, OpMode.Auto)]
    [InlineData(2026, 11, 20, 2, 0, 0, 1, OpMode.Manual)]
    [InlineData(2026, 11, 21, 1, 0, 0, 1, OpMode.Manual)]
    [InlineData(2026, 11, 27, 1, 0, 0, 1, OpMode.Manual)]
    [InlineData(2026, 12, 4, 0, 0, 0, 1, OpMode.Auto)]
    [InlineData(2026, 12, 18, 1, 0, 0, 1, OpMode.Auto)]
    [InlineData(2027, 1, 1, 1, 0, 0, 1, OpMode.Auto)]
    [InlineData(2027, 7, 2, 0, 0, 0, 2, OpMode.Auto)]
    [InlineData(2027, 7, 2, 2, 0, 0, 2, OpMode.Manual)]
    public void PeriodicIncreaseWindowOverridesPriceRulesEveryFourteenDays(
        int year, int month, int day, int hour, int minute, int second, int offsetHours, OpMode expectedMode)
    {
        var time = new DateTimeOffset(year, month, day, hour, minute, second, TimeSpan.FromHours(offsetHours));
        var price = new EnergyPrice
        {
            StartsAt = time,
            Total = 10m,
            Level = EnergyPriceLevel.VeryExpensive
        };

        var targets = DeviceTargetsPlanner.Create(price, [price], new DeviceSettingsProfile(), time);

        Assert.Equal(expectedMode, targets.OpMode);
    }

    [Theory]
    [InlineData(EnergyPriceLevel.VeryCheap, 27, 13, 23, 61, ComfortMode.Normal, OpMode.Auto)]
    [InlineData(EnergyPriceLevel.Cheap, 25, 12, 22, 63, ComfortMode.Normal, OpMode.Auto)]
    [InlineData(EnergyPriceLevel.Normal, 23, 11, 21, 65, ComfortMode.Economy, OpMode.Auto)]
    [InlineData(EnergyPriceLevel.Expensive, 21, 10, 20, 67, ComfortMode.Economy, OpMode.Manual)]
    [InlineData(EnergyPriceLevel.VeryExpensive, 19, 9, 19, 69, ComfortMode.Economy, OpMode.Manual)]
    [InlineData(EnergyPriceLevel.Unknown, 23, 11, 21, 65, ComfortMode.Economy, OpMode.Auto)]
    public void ExternalPriceLevelsChangeDeviceTargets(
        EnergyPriceLevel level, int bath, int llvpGree, int llvpHero, int humidity,
        ComfortMode comfortMode, OpMode opMode)
    {
        var time = new DateTimeOffset(2026, 1, 4, 5, 0, 0, TimeSpan.FromHours(1));
        var price = new EnergyPrice { StartsAt = time, Total = 0.1m, Level = level };

        var targets = DeviceTargetsPlanner.Create(price, [price], new DeviceSettingsProfile(), time);

        Assert.Equal(0, targets.HeatOffset);
        Assert.Equal(bath, targets.ThermostatBathTemperature);
        Assert.Equal(llvpGree, targets.LlvpGreeTemperature);
        Assert.Equal(llvpHero, targets.LlvpHeroTemperature);
        Assert.Equal(humidity, targets.DehumidifierTargetHumidity);
        Assert.Equal(comfortMode, targets.ComfortMode);
        Assert.Equal(opMode, targets.OpMode);
    }

    [Fact]
    public void TimeRulesModifyComfortThermostatsAndOperationMode()
    {
        var price = new EnergyPrice
        {
            StartsAt = MondayMidday.AddMinutes(-1),
            Total = 0.1m,
            Level = EnergyPriceLevel.VeryCheap
        };

        var targets = DeviceTargetsPlanner.Create(price, [price], new DeviceSettingsProfile(), MondayMidday);

        Assert.Equal(ComfortMode.Economy, targets.ComfortMode);
        Assert.Equal(OpMode.Manual, targets.OpMode);
        Assert.Equal(25, targets.ThermostatBathTemperature);
    }

    [Fact]
    public void MidnightRulesLowerBathroomTargetsWithoutChangingGarageTarget()
    {
        var time = new DateTimeOffset(2026, 1, 4, 1, 0, 0, TimeSpan.FromHours(1));
        var price = new EnergyPrice
        {
            StartsAt = time,
            Total = 0.1m,
            Level = EnergyPriceLevel.Cheap
        };

        var targets = DeviceTargetsPlanner.Create(price, [price], new DeviceSettingsProfile(), time);

        Assert.Equal(ComfortMode.Economy, targets.ComfortMode);
        Assert.Equal(OpMode.Auto, targets.OpMode);
        Assert.Equal(21, targets.ThermostatBathTemperature);
        Assert.Equal(12, targets.LlvpGreeTemperature);
        Assert.Equal(22, targets.LlvpHeroTemperature);
    }
}
