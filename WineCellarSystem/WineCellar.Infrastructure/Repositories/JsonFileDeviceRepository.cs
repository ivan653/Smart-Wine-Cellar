using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WineCellar.Domain.Entities;
using WineCellar.Domain.Enums;
using WineCellar.Domain.Interfaces;

namespace WineCellar.Infrastructure.Repositories;

/// <summary>
/// Постійний файловий репозиторій на базі JSON, що зберігає стан обладнання між перезапусками API.
/// </summary>
public sealed class JsonFileDeviceRepository : IDeviceRepository
{
    private readonly string _storagePath;
    private readonly ILogger<JsonFileDeviceRepository> _logger;
    private readonly SemaphoreSlim _mutex = new(1, 1);
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public JsonFileDeviceRepository(
        IConfiguration configuration,
        ILogger<JsonFileDeviceRepository> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        var connectionString = configuration.GetConnectionString("WineCellarDatabase");
        var rawPath = ExtractDataSourcePath(connectionString);
        _storagePath = Path.GetFullPath(rawPath);

        var directory = Path.GetDirectoryName(_storagePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    public bool CanAccessStorage()
    {
        try
        {
            var directory = Path.GetDirectoryName(_storagePath);
            return string.IsNullOrWhiteSpace(directory) || Directory.Exists(directory);
        }
        catch
        {
            return false;
        }
    }

    public async Task<CellarDevice?> GetByIdAsync(Guid id)
    {
        await _mutex.WaitAsync();
        try
        {
            var devices = await ReadDevicesInternalAsync();
            return devices.FirstOrDefault(d => d.Id == id);
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<IEnumerable<CellarDevice>> GetAllAsync()
    {
        await _mutex.WaitAsync();
        try
        {
            return await ReadDevicesInternalAsync();
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task AddAsync(CellarDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);

        await _mutex.WaitAsync();
        try
        {
            var devices = await ReadDevicesInternalAsync();
            if (devices.Any(d => d.Id == device.Id))
            {
                throw new InvalidOperationException($"Пристрій із Id '{device.Id}' вже існує.");
            }

            devices.Add(device);
            await WriteDevicesInternalAsync(devices);
            _logger.LogInformation("Збережено новий пристрій {DeviceId} ({DeviceName}) у постійне сховище.", device.Id, device.Name);
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task UpdateAsync(CellarDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);

        await _mutex.WaitAsync();
        try
        {
            var devices = await ReadDevicesInternalAsync();
            var index = devices.FindIndex(d => d.Id == device.Id);
            if (index >= 0)
            {
                devices[index] = device;
                await WriteDevicesInternalAsync(devices);
                _logger.LogInformation("Оновлено пристрій {DeviceId} у постійному сховищі.", device.Id);
            }
        }
        finally
        {
            _mutex.Release();
        }
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        await _mutex.WaitAsync();
        try
        {
            var devices = await ReadDevicesInternalAsync();
            var existing = devices.FirstOrDefault(d => d.Id == id);
            if (existing is null)
            {
                return false;
            }

            devices.Remove(existing);
            await WriteDevicesInternalAsync(devices);
            _logger.LogInformation("Видалено пристрій {DeviceId} із постійного сховища.", id);
            return true;
        }
        finally
        {
            _mutex.Release();
        }
    }

    private async Task<List<CellarDevice>> ReadDevicesInternalAsync()
    {
        if (!File.Exists(_storagePath))
        {
            return new List<CellarDevice>();
        }

        var json = await File.ReadAllTextAsync(_storagePath);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<CellarDevice>();
        }

        var records = JsonSerializer.Deserialize<List<StoredDeviceRecord>>(json, _jsonOptions) ?? new();
        return records.Select(r =>
        {
            var device = new CellarDevice(r.Name, r.Type);
            typeof(CellarDevice).GetProperty(nameof(CellarDevice.Id))!.SetValue(device, r.Id);
            if (r.IsEnabled)
            {
                device.Activate();
            }
            return device;
        }).ToList();
    }

    private async Task WriteDevicesInternalAsync(List<CellarDevice> devices)
    {
        var records = devices.Select(d => new StoredDeviceRecord(d.Id, d.Name, d.Type, d.IsEnabled)).ToList();
        var json = JsonSerializer.Serialize(records, _jsonOptions);
        await File.WriteAllTextAsync(_storagePath, json);
    }

    private static string ExtractDataSourcePath(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return "data/winecellar.db.json";
        }

        const string prefix = "Data Source=";
        var idx = connectionString.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);
        if (idx >= 0)
        {
            return connectionString[(idx + prefix.Length)..].Trim().TrimEnd(';');
        }

        return connectionString.Trim();
    }

    private sealed record StoredDeviceRecord(Guid Id, string Name, DeviceType Type, bool IsEnabled);
}
