using WineCellar.Domain.Entities;

namespace WineCellar.Domain.Interfaces;

public interface IDeviceRepository
{
    Task<CellarDevice?> GetByIdAsync(Guid id);
    Task<IEnumerable<CellarDevice>> GetAllAsync();
    Task AddAsync(CellarDevice device);
    Task UpdateAsync(CellarDevice device);
    Task<bool> DeleteAsync(Guid id);
}
