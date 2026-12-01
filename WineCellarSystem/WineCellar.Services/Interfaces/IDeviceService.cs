using WineCellar.Services.DTOs;

namespace WineCellar.Services.Interfaces;

public interface IDeviceService
{
    Task<DeviceDto?> GetDeviceDetailsAsync(Guid id);
    Task<IReadOnlyList<DeviceDto>> GetAllDevicesAsync();
    Task<IReadOnlyList<DeviceDto>> SearchDevicesAsync(string query);
    Task<DeviceDto> CreateDeviceAsync(CreateDeviceRequest request);
    Task<DeviceDto?> UpdateDeviceAsync(Guid id, UpdateDeviceRequest request);
    Task<bool> SetDeviceStateAsync(Guid id, string status);
    Task<bool> DeleteDeviceAsync(Guid id);
}
