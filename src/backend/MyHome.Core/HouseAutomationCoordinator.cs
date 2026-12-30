using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MyHome.Core.Exceptions;
using MyHome.Core.Extensions;
using MyHome.Core.Interfaces;
using MyHome.Core.Models.Audit;
using MyHome.Core.Models.EnergySupplier;
using MyHome.Core.Models.EnergySupplier.Enums;
using MyHome.Core.Models.Entities.Constants;
using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core.Models.PriceCalculations;
using MyHome.Core.PriceCalculations;

namespace MyHome.Core;

public class HouseAutomationCoordinator(
    IEnergySupplierClient energySupplierClient,
    IHeatPumpClient heatPumpClient,
    IDehumidifierClient dehumidifierClient,
    [FromKeyedServices("thermostatBathOne")] IThermostatClient bathOneThermostat,
    [FromKeyedServices("thermostatBathZero")] IThermostatClient bathZeroThermostat,
    [FromKeyedServices("llvpGree")] IThermostatClient llvpGreeThermostat,
    [FromKeyedServices("llvpHero")] IThermostatClient llvpHeroThermostat,
    IFanSpeedClient llvpHeroFan,
    IRepository<DeviceSettingsProfile> deviceSettingsRepository,
    IEnergyConsumptionClient currentEnergyConsumptionClient,
    IRepository<AuditEvent> auditRepository,
    AutomationStatusStore statusStore,
    ILogger<HouseAutomationCoordinator> logger)
{
    private const decimal HourlyConsumptionLimitKWH = 3;

    // Scheduled and on-demand runs must not overlap, or an older run could overwrite newer device targets.
    private static readonly SemaphoreSlim RunLock = new(1, 1);

    private readonly IEnergySupplierClient _energySupplierClient = energySupplierClient;
    private readonly IHeatPumpClient _heatPumpClient = heatPumpClient ?? throw new ArgumentNullException(nameof(heatPumpClient));
    private readonly IDehumidifierClient _dehumidifierClient = dehumidifierClient ?? throw new ArgumentNullException(nameof(dehumidifierClient));
    private readonly IThermostatClient _bathOneThermostat = bathOneThermostat;
    private readonly IThermostatClient _bathZeroThermostat = bathZeroThermostat;
    private readonly IThermostatClient _llvpGreeThermostat = llvpGreeThermostat;
    private readonly IThermostatClient _llvpHeroThermostat = llvpHeroThermostat;
    private readonly IFanSpeedClient _llvpHeroFan = llvpHeroFan;
    private readonly IRepository<DeviceSettingsProfile> _deviceSettingsRepository = deviceSettingsRepository;
    private readonly IEnergyConsumptionClient _currentEnergyConsumptionClient = currentEnergyConsumptionClient ?? throw new ArgumentNullException(nameof(currentEnergyConsumptionClient));
    private readonly IRepository<AuditEvent> _auditRepository = auditRepository;
    private readonly ILogger<HouseAutomationCoordinator> _logger = logger;

    public async Task<AutomationStatus> RunCurrentPeriodAutomationAsync(CancellationToken cancellationToken = default)
    {
        await RunLock.WaitAsync(cancellationToken);
        try
        {
            return await RunAutomationAsync(cancellationToken);
        }
        finally
        {
            RunLock.Release();
        }
    }

    private async Task<AutomationStatus> RunAutomationAsync(CancellationToken cancellationToken)
    {
        var (prices, profile) = await GetPlanningInputsAsync();

        var now = DateTimeOffset.Now;

        var priceNow = EnergyPriceCalculator.GetForSpecificDate(now, prices);

        var plannedSettings = DeviceTargetsPlanner.Create(priceNow, prices, profile, now);
        var deviceSettings = await ApplyDemandChargeMitigation(plannedSettings, profile, now, cancellationToken);
        var highConsumption = !ReferenceEquals(plannedSettings, deviceSettings);

        _logger.LogInformation(
            "PriceNow: StartsAt={StartsAt}, PriceTotal={PriceTotal}, PriceLevel={PriceLevel} | " +
            "DeviceSettings: HeatOffset={HeatOffset}, ComfortMode={ComfortMode}, OpMode={OpMode}, " +
            "BathTemp={BathTemp}, LlvpGreeTemp={LlvpGreeTemp}, LlvpHeroTemp={LlvpHeroTemp}, " +
            "DehumidifierTargetHumidity={DehumidifierTargetHumidity}",
            priceNow.StartsAt,
            priceNow.Total,
            priceNow.Level,
            deviceSettings.HeatOffset,
            deviceSettings.ComfortMode,
            deviceSettings.OpMode,
            deviceSettings.ThermostatBathTemperature,
            deviceSettings.LlvpGreeTemperature,
            deviceSettings.LlvpHeroTemperature,
            deviceSettings.DehumidifierTargetHumidity);

        var (heroUpdated, bathUpdated) = await ApplyDeviceSettings(deviceSettings, cancellationToken);

        var status = AutomationStatusFactory.Create(
            deviceSettings,
            priceNow.Level,
            profile,
            now,
            highConsumption,
            heroFailed: !heroUpdated,
            bathFailed: !bathUpdated);
        statusStore.Latest = status;
        return status;
    }

    private static int GetHeroFanSpeed(TimeOnly now) => now.IsBetween(new TimeOnly(18, 0), new TimeOnly(22, 0)) ? 3 : 4;

    private async Task<(IReadOnlyList<EnergyPrice> Prices, DeviceSettingsProfile Profile)> GetPlanningInputsAsync()
    {
        var profile = await _deviceSettingsRepository.GetByIdAsync(EntityIdConstants.DeviceSettingsId)
            ?? throw new EntityNotFoundException(EntityIdConstants.DeviceSettingsId);
        var prices = EnergyPriceLevelCalculator.Calculate(await _energySupplierClient.GetEnergyPrices(), profile)
            .OrderBy(price => price.StartsAt)
            .ToList();
        return (prices, profile);
    }

    private async Task<(bool HeroUpdated, bool BathUpdated)> ApplyDeviceSettings(DeviceTargets deviceSettings, CancellationToken cancellationToken)
    {
        var configureHeatPumpTask = ExecuteDeviceUpdateSafely(
            "heat pump",
            () => ConfigureHeatPump(deviceSettings, cancellationToken));
        var updateBathZeroThermostatTask = ExecuteDeviceUpdateSafely(
            "bath zero thermostat",
            () => _bathZeroThermostat.UpdateSetTemperatureAsync(deviceSettings.ThermostatBathTemperature));
        var updateBathOneThermostatTask = ExecuteDeviceUpdateSafely(
            "bath one thermostat",
            () => _bathOneThermostat.UpdateSetTemperatureAsync(deviceSettings.ThermostatBathTemperature));
        var updateLlvpGreeThermostatTask = ExecuteDeviceUpdateSafely(
            "llvp gree thermostat",
            () => _llvpGreeThermostat.UpdateSetTemperatureAsync(deviceSettings.LlvpGreeTemperature));
        var updateLlvpHeroThermostatTask = ExecuteDeviceUpdateSafely(
            "llvp hero thermostat",
            () => _llvpHeroThermostat.UpdateSetTemperatureAsync(deviceSettings.LlvpHeroTemperature));
        var updateLlvpHeroFanTask = ExecuteDeviceUpdateSafely(
            "llvp hero fan",
            () => _llvpHeroFan.SetFanSpeedAsync(GetHeroFanSpeed(TimeOnly.FromDateTime(DateTime.Now)), cancellationToken));
        var configureDehumidifierTask = ExecuteDeviceUpdateSafely(
            "dehumidifier",
            () => _dehumidifierClient.SetTargetHumidityAsync(deviceSettings.DehumidifierTargetHumidity, cancellationToken));

        await Task.WhenAll(
            configureHeatPumpTask,
            updateBathZeroThermostatTask,
            updateBathOneThermostatTask,
            updateLlvpGreeThermostatTask,
            updateLlvpHeroThermostatTask,
            updateLlvpHeroFanTask,
            configureDehumidifierTask);

        return (
            await updateLlvpHeroThermostatTask,
            await updateBathZeroThermostatTask && await updateBathOneThermostatTask);
    }

    private async Task<bool> ExecuteDeviceUpdateSafely(string deviceName, Func<Task> update)
    {
        try
        {
            await update();
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update {DeviceName}", deviceName);
            return false;
        }
    }

    private async Task<DeviceTargets> ApplyDemandChargeMitigation(
        DeviceTargets settings,
        DeviceSettingsProfile profile,
        DateTimeOffset at,
        CancellationToken cancellationToken)
    {
        if (!at.DateTime.IsWeekdayDayTime())
        {
            return settings;
        }

        try
        {
            var accumulatedConsumptionCurrentHour = await _currentEnergyConsumptionClient.GetAccumulatedConsumptionCurrentHourAsync(cancellationToken);
            if (accumulatedConsumptionCurrentHour > HourlyConsumptionLimitKWH)
            {
                _logger.LogInformation(
                    "Accumulated Consumption Current Hour {Consumption} is above the threshold {Threshold} kWh.",
                    accumulatedConsumptionCurrentHour,
                    HourlyConsumptionLimitKWH);

                await _auditRepository.UpsertAsync(new AuditEvent
                {
                    Description = "Accumulated consumption current hour exceeded threshold. Setting EnergyPriceLevel to VeryExpensive",
                    NewValue = accumulatedConsumptionCurrentHour,
                    OldValue = HourlyConsumptionLimitKWH
                });

                return DeviceTargetsFactory.CreateFromLevel(EnergyPriceLevel.VeryExpensive, profile);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read accumulated consumption from Home Assistant");
        }

        return settings;
    }

    private async Task ConfigureHeatPump(DeviceTargets settings, CancellationToken cancellationToken)
    {
        await _heatPumpClient.UpdateHeat(settings.HeatOffset, cancellationToken);
        await _heatPumpClient.UpdateComfortMode(settings.ComfortMode, cancellationToken);
        await _heatPumpClient.UpdateOpMode(settings.OpMode, cancellationToken);
    }
}