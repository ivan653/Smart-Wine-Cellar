using WineCellar.Domain.Enums;

namespace WineCellar.Domain.Entities;

public class CellarDevice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public DeviceType Type { get; set; }
    public decimal? Temperature { get; set; }
    public decimal? Humidity { get; set; }
    public string Status { get; set; } = "Offline";
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;

    public bool IsEnabled => string.Equals(Status, "Online", StringComparison.OrdinalIgnoreCase);

    public CellarDevice()
    {
    }

    public CellarDevice(string name, DeviceType type, decimal? temperature = null, decimal? humidity = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Назва пристрою не може бути порожньою.",
                nameof(name));
        }

        Name = name.Trim();
        Type = type;
        Temperature = temperature;
        Humidity = humidity;
        Status = "Offline";
        LastUpdated = DateTime.UtcNow;
    }

    public void UpdateDetails(string name, DeviceType type, decimal? temperature = null, decimal? humidity = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Назва пристрою не може бути порожньою.",
                nameof(name));
        }

        Name = name.Trim();
        Type = type;
        Temperature = temperature;
        Humidity = humidity;
        LastUpdated = DateTime.UtcNow;
    }

    public void SetStatus(string status)
    {
        Status = status;
        LastUpdated = DateTime.UtcNow;
    }

    public void Activate() => SetStatus("Online");

    public void Deactivate() => SetStatus("Offline");
}
