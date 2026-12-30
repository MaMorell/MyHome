using MyHome.Core.Models.Entities.Profiles;
using MyHome.Infrastructure.Repositories;

namespace MyHome.Infrastructure.Tests;

public sealed class FileRepositoryTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("myhome-tests-").FullName;

    [Fact]
    public async Task ReadsDuringWritesNeverFallBackToDefaults()
    {
        var repository = new FileRepository<DeviceSettingsProfile>(_directory);
        var id = Guid.NewGuid();
        await repository.UpsertAsync(new DeviceSettingsProfile { Id = id, LlvpHeroTemperatureBaseline = 17 });

        var writer = Task.Run(async () =>
        {
            for (var i = 0; i < 100; i++)
            {
                await repository.UpsertAsync(new DeviceSettingsProfile { Id = id, LlvpHeroTemperatureBaseline = 18 });
            }
        });
        while (!writer.IsCompleted)
        {
            Assert.NotEqual(21, (await repository.GetByIdAsync(id)).LlvpHeroTemperatureBaseline);
        }

        await writer;
        var reopened = new FileRepository<DeviceSettingsProfile>(_directory);
        Assert.Equal(18, (await reopened.GetByIdAsync(id)).LlvpHeroTemperatureBaseline);
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
