using Microsoft.Extensions.Diagnostics.HealthChecks;
using WineCellar.Infrastructure.Data;

namespace WineCellar.API.Health;

public sealed class StorageHealthCheck : IHealthCheck
{
    private readonly WineCellarDbContext _dbContext;

    public StorageHealthCheck(WineCellarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (await _dbContext.Database.CanConnectAsync(cancellationToken))
            {
                return HealthCheckResult.Healthy("База даних SQLite доступна.");
            }

            return HealthCheckResult.Unhealthy("Не вдалося підключитися до бази даних SQLite.");
        }
        catch
        {
            return HealthCheckResult.Unhealthy("Помилка перевірки доступності бази даних.");
        }
    }
}
