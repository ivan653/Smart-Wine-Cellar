using WineCellar.Domain.Entities;
using WineCellar.Domain.Interfaces;
using WineCellar.Services.DTOs;
using WineCellar.Services.Interfaces;

namespace WineCellar.Services.Services;

public class DeviceService : IDeviceService
{
    private readonly IDeviceRepository _repository;

    public DeviceService(IDeviceRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public async Task<DeviceDto?> GetDeviceDetailsAsync(Guid id)
    {
        var device = await _repository.GetByIdAsync(id);
        return device is null ? null : MapToDto(device);
    }

    public async Task<IReadOnlyList<DeviceDto>> GetAllDevicesAsync()
    {
        var devices = await _repository.GetAllAsync();
        return devices.Select(MapToDto).ToList();
    }

    public async Task<IReadOnlyList<DeviceDto>> SearchDevicesAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return await GetAllDevicesAsync();
        }

        var devices = await _repository.GetAllAsync();
        var normalizedQuery = query.Trim();

        return devices
            .Where(device => device.Name.Contains(normalizedQuery, StringComparison.OrdinalIgnoreCase))
            .Select(MapToDto)
            .ToList();
    }

    public async Task<DeviceDto> CreateDeviceAsync(CreateDeviceRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var device = new CellarDevice(request.Name, request.Type, request.Temperature, request.Humidity);
        await _repository.AddAsync(device);
        return MapToDto(device);
    }

    public async Task<DeviceDto?> UpdateDeviceAsync(Guid id, UpdateDeviceRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var device = await _repository.GetByIdAsync(id);
        if (device is null)
        {
            return null;
        }

        device.UpdateDetails(request.Name, request.Type, request.Temperature, request.Humidity);
        await _repository.UpdateAsync(device);
        return MapToDto(device);
    }

    public async Task<bool> SetDeviceStateAsync(Guid id, string status)
    {
        var device = await _repository.GetByIdAsync(id);
        if (device is null)
        {
            return false;
        }

        device.SetStatus(status);
        await _repository.UpdateAsync(device);
        return true;
    }

    public Task<bool> DeleteDeviceAsync(Guid id)
    {
        return _repository.DeleteAsync(id);
    }

    private static DeviceDto MapToDto(CellarDevice device)
    {
        return new DeviceDto
        {
            Id = device.Id,
            Name = device.Name,
            Type = device.Type.ToString(),
            Temperature = device.Temperature,
            Humidity = device.Humidity,
            Status = device.Status,
            IsEnabled = device.IsEnabled,
            LastUpdated = device.LastUpdated
        };
    }
}
