namespace WineCellar.Services.DTOs;

public class DeviceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public decimal? Temperature { get; set; }
    public decimal? Humidity { get; set; }
    public string Status { get; set; } = "Offline";
    public bool IsEnabled { get; set; }
    public DateTime LastUpdated { get; set; }
}
