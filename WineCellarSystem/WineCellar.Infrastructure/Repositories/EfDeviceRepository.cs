using Microsoft.EntityFrameworkCore;
using WineCellar.Domain.Entities;
using WineCellar.Domain.Interfaces;
using WineCellar.Infrastructure.Data;

namespace WineCellar.Infrastructure.Repositories;

public class EfDeviceRepository : IDeviceRepository
{
    private readonly WineCellarDbContext _context;

    public EfDeviceRepository(WineCellarDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<CellarDevice>> GetAllAsync()
    {
        return await _context.Devices
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<CellarDevice?> GetByIdAsync(Guid id)
    {
        return await _context.Devices.FindAsync(id);
    }

    public async Task AddAsync(CellarDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);

        await _context.Devices.AddAsync(device);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(CellarDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);

        _context.Devices.Update(device);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var device = await GetByIdAsync(id);
        if (device is null)
        {
            return false;
        }

        _context.Devices.Remove(device);
        await _context.SaveChangesAsync();
        return true;
    }
}
