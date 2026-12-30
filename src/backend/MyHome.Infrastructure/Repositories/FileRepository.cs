using MyHome.Core.Interfaces;
using MyHome.Core.Models.Entities;
using MyHome.Core.Models.Exceptions;
using System.Text.Json;

namespace MyHome.Infrastructure.Repositories;

public class FileRepository<T> : IRepository<T> where T : IEntity, new()
{
    // Keeps reads and writes apart, so a read during a save can't fall back to default settings.
    private static readonly SemaphoreSlim FileLock = new(1, 1);

    private readonly string _filePath;

    public FileRepository(string? directory = null)
    {
        var appDataFolder = directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".myhomeapp");

        Directory.CreateDirectory(appDataFolder);

        _filePath = Path.Combine(appDataFolder, $"{typeof(T).Name}.json");

        if (!File.Exists(_filePath))
        {
            File.Create(_filePath).Dispose();
        }
    }

    public async Task<IEnumerable<T>> GetAllAsync()
    {
        try
        {
            string jsonString;
            await FileLock.WaitAsync();
            try
            {
                jsonString = await File.ReadAllTextAsync(_filePath);
            }
            finally
            {
                FileLock.Release();
            }

            if (string.IsNullOrEmpty(jsonString))
            {
                return [];
            }

            return JsonSerializer.Deserialize<IEnumerable<T>>(jsonString) ?? [];
        }
        catch (FileNotFoundException)
        {
            return [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public async Task<T> GetByIdAsync(Guid id)
    {
        var allItems = await GetAllAsync();

        var result = allItems.FirstOrDefault(item => item.Id == id);

        result ??= new T();
        result.Id = id;

        return result;
    }

    public async Task AddAsync(T entity)
    {
        var allItems = await GetAllAsync();
        if (allItems.Any(item => item.Id == entity.Id))
        {
            throw new DuplicateException(entity.Id);
        }

        var updatedItems = allItems.Append(entity);
        await SaveToFileAsync(updatedItems);
    }

    public async Task UpdateAsync(T entity)
    {
        var allItems = await GetAllAsync();
        var existingItem = allItems.FirstOrDefault(item => item.Id == entity.Id)
            ?? throw new NotFoundException<T>(entity.Id);

        var updatedItems = allItems.Where(item => item.Id != entity.Id).Append(entity);
        await SaveToFileAsync(updatedItems);
    }

    public async Task DeleteAsync(Guid id)
    {
        var allItems = await GetAllAsync();
        if (!allItems.Any(item => item.Id == id))
        {
            throw new NotFoundException<T>(id);
        }
        var updatedItems = allItems.Where(item => item.Id != id);
        await SaveToFileAsync(updatedItems);
    }

    public async Task UpsertAsync(T entity)
    {
        var allItems = await GetAllAsync();
        if (allItems.Any(item => item.Id == entity.Id))
        {
            await UpdateAsync(entity);
        }
        else
        {
            await AddAsync(entity);
        }
    }

    private async Task SaveToFileAsync(IEnumerable<T> items)
    {
        var jsonString = JsonSerializer.Serialize(items);
        var temporaryPath = _filePath + ".tmp";

        await FileLock.WaitAsync();
        try
        {
            // Replacing the file in one step keeps the old settings if the Pi loses power mid-write.
            await File.WriteAllTextAsync(temporaryPath, jsonString);
            await ReplaceFileAsync(temporaryPath);
        }
        finally
        {
            FileLock.Release();
        }
    }

    private async Task ReplaceFileAsync(string temporaryPath)
    {
        // On Windows a virus scanner can hold the file for a moment, which makes the replace fail.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(temporaryPath, _filePath, overwrite: true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && attempt < 10)
            {
                await Task.Delay(20 * attempt);
            }
        }
    }
}
