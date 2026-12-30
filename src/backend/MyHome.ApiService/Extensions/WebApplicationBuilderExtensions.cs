using MyHome.Core.Interfaces;
using MyHome.Core.Models.Audit;
using MyHome.Core.Models.Entities;
using MyHome.Core.Models.Entities.Profiles;
using MyHome.Core.PriceCalculations;
using MyHome.Core;
using MyHome.Infrastructure;
using MyHome.Infrastructure.Http;
using MyHome.Infrastructure.Integrations.EnergySupplier;
using MyHome.Infrastructure.Integrations.HeatPump;
using MyHome.Infrastructure.Integrations.HomeAssistant;
using MyHome.Infrastructure.Integrations.Thermostats;
using MyHome.Infrastructure.Options;
using MyHome.Infrastructure.Repositories;
using System.Net.Http.Headers;
using Tibber.Sdk;

namespace MyHome.ApiService.Extensions;

public static class WebApplicationBuilderExtensions
{
    public static IServiceCollection RegisterLocalDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IRepository<AuditEvent>, InMemoryRepository<AuditEvent>>();
        services.AddScoped<IRepository<DeviceSettingsProfile>, FileRepository<DeviceSettingsProfile>>();
        services.AddScoped<IEnergySupplierClient, TibberEnergySupplierClient>();

        services.AddSingleton<AutomationStatusStore>();
        services.AddScoped<HouseAutomationCoordinator>();
        services.AddScoped<DeviceTargetsFactory>();

        services.AddEbecoClient(configuration);
        services.AddMyUplinkClient(configuration);
        services.AddTibberClient(configuration);
        services.AddHomeAssistantClient(configuration);

        return services;
    }

    private static IServiceCollection AddTibberClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped(serviceProvider =>
        {
            var accessToken = configuration["TibberApiClient:AccessToken"]
                ?? throw new KeyNotFoundException("TibberApiClient:AccessToken is missing in appsettings.json");

            var userAgent = new ProductInfoHeaderValue("My-home-automation-system", "1.2");

            return new TibberApiClient(accessToken, userAgent);
        });

        return services;
    }

    private static IServiceCollection AddMyUplinkClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<NibeHeatPumpOptions>(configuration.GetSection("NibeHeatPumpOptions"));
        services.AddScoped<IHeatPumpClient, NibeClient>();
        return services;
    }

    private static IServiceCollection AddEbecoClient(this IServiceCollection services, IConfiguration configuration)
    {
        var ebecoOptionsSection = configuration.GetSection("ThermostatEbeco");
        var ebecoOptions = ebecoOptionsSection.Get<EbecoOptions>() ?? throw new InvalidOperationException($"Failed to get {nameof(EbecoOptions)}");
        services.Configure<EbecoOptions>(ebecoOptionsSection);
        services.AddTransient<EbecoAuthHandler>();

        // First: Register HttpClient with the concrete type
        services
            .AddHttpClient<EbecoConnectClient>(httpClient =>
                httpClient.BaseAddress = new Uri("https://api.ebecoconnect.com"))
            .AddHttpMessageHandler<EbecoAuthHandler>();

        services.AddKeyedScoped<IThermostatClient>("thermostatBathOne", (sp, key) =>
            sp.GetRequiredService<EbecoConnectClient>());

        return services;
    }

    private static IServiceCollection AddHomeAssistantClient(this IServiceCollection services, IConfiguration configuration)
    {
        var homeAssistantOptionsSection = configuration.GetSection(HomeAssistantOptions.ConfigurationSection);
        var homeAssistantOptions = homeAssistantOptionsSection.Get<HomeAssistantOptions>()
            ?? throw new InvalidOperationException($"Failed to get {nameof(HomeAssistantOptions)}");
        services.Configure<HomeAssistantOptions>(homeAssistantOptionsSection);
        services.AddTransient<HomeAssistantAuthHandler>();

        services
            .AddHttpClient<HomeAssistantHttpClient>(httpClient =>
                httpClient.BaseAddress = homeAssistantOptions.BaseAddress)
            .AddHttpMessageHandler<HomeAssistantAuthHandler>();

        services.AddScoped<IEnergyConsumptionClient, HomeAssistantEnergyClient>();
        services.AddScoped<IDehumidifierClient, DehumidifierClient>();
        services.AddKeyedScoped<IThermostatClient>("thermostatBathZero", (sp, _) =>
            new ThermostatClient(
                sp.GetRequiredService<HomeAssistantHttpClient>(),
                "climate.thermostat_bath0_thermostat"));
        services.AddKeyedScoped<IThermostatClient>("llvpGree", (sp, _) =>
            new ThermostatClient(
                sp.GetRequiredService<HomeAssistantHttpClient>(),
                "climate.c03937056c70"));
        services.AddKeyedScoped("llvpHero", (sp, _) =>
            new ThermostatClient(
                sp.GetRequiredService<HomeAssistantHttpClient>(),
                "climate.living_room_hero_pumpen"));
        services.AddKeyedScoped<IThermostatClient>("llvpHero", (sp, _) =>
            sp.GetRequiredKeyedService<ThermostatClient>("llvpHero"));
        services.AddScoped<IFanSpeedClient>(sp =>
            sp.GetRequiredKeyedService<ThermostatClient>("llvpHero"));

        return services;
    }
}