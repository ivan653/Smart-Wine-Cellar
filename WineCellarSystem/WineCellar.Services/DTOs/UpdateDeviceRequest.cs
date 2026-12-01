using WineCellar.Domain.Enums;

namespace WineCellar.Services.DTOs;

public sealed class UpdateDeviceRequest
{
    public string Name { get; set; } = string.Empty;
    public DeviceType Type { get; set; }
    public decimal? Temperature { get; set; }
    public decimal? Humidity { get; set; }
}
