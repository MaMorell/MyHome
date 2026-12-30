using Aspire.Hosting.Docker.Resources.ServiceNodes;

var builder = DistributedApplication.CreateBuilder(args);

// The API keeps saved settings under its home directory; without a volume a redeploy loses them.
// Mount the whole home directory: it exists in the image, so the volume gets the app user's ownership.
const string apiDataVolume = "myhome-api-data";

builder.AddDockerComposeEnvironment("compose")
    .ConfigureComposeFile(file => file.AddVolume(new Volume { Name = apiDataVolume, Driver = "local" }));

var tibberAccessToken = builder.AddParameter("TibberApiClientAccessToken", secret: true);
var ebecoPassword = builder.AddParameter("ThermostatEbecoPassword", secret: true);
var homeAssistantAccessToken = builder.AddParameter("HomeAssistantAccessToken", secret: true);

var apiService = builder
    .AddDotnetProject("myhome-api", Path.Combine("..", "..", "backend", "MyHome.ApiService", "MyHome.ApiService.csproj"))
    .WithEnvironment("TibberApiClient__AccessToken", tibberAccessToken)
    .WithEnvironment("ThermostatEbeco__Password", ebecoPassword)
    .WithEnvironment("HomeAssistant__AccessToken", homeAssistantAccessToken)
    .WithEnvironment("TZ", "Europe/Stockholm")
    .PublishAsDockerComposeService((_, service) =>
    {
        service.Restart = "unless-stopped";
        service.AddVolume(new Volume { Name = apiDataVolume, Type = "volume", Source = apiDataVolume, Target = "/home/app" });
    });

builder.AddDotnetProject("myhome-web", Path.Combine("..", "..", "frontend", "MyHome.Web", "MyHome.Web.csproj"))
    .WithReference(apiService)
    .WithExternalHttpEndpoints()
    .WithEnvironment("TZ", "Europe/Stockholm")
    .PublishAsDockerComposeService((_, service) =>
    {
        service.Restart = "unless-stopped";
        service.Ports = ["5001:${MYHOME_WEB_PORT}"];
    });

builder.Build().Run();
