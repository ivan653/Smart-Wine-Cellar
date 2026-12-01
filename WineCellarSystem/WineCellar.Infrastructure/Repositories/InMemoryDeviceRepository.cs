using WineCellar.Domain.Entities;
using WineCellar.Domain.Interfaces;

namespace WineCellar.Infrastructure.Repositories;

public class InMemoryDeviceRepository : IDeviceRepository
{
    private readonly List<CellarDevice> _devices = new();

    public Task<CellarDevice?> GetByIdAsync(Guid id)
    {
        var device = _devices.FirstOrDefault(d => d.Id == id);
        return Task.FromResult(device);
    }

    public Task<IEnumerable<CellarDevice>> GetAllAsync()
    {
        IEnumerable<CellarDevice> devices = _devices.ToList();
        return Task.FromResult(devices);
    }

    public Task AddAsync(CellarDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);

        if (_devices.Any(d => d.Id == device.Id))
        {
            throw new InvalidOperationException(
                $"Пристрій із Id '{device.Id}' вже існує.");
        }

        _devices.Add(device);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(CellarDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);

        var index = _devices.FindIndex(d => d.Id == device.Id);
        if (index >= 0)
        {
            _devices[index] = device;
        }

        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(Guid id)
    {
        var existing = _devices.FirstOrDefault(d => d.Id == id);
        if (existing is null)
        {
            return Task.FromResult(false);
        }

        _devices.Remove(existing);
        return Task.FromResult(true);
    }
}
