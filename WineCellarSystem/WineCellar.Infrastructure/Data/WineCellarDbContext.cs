using Microsoft.EntityFrameworkCore;
using WineCellar.Domain.Entities;

namespace WineCellar.Infrastructure.Data;

public class WineCellarDbContext : DbContext
{
    public WineCellarDbContext(DbContextOptions<WineCellarDbContext> options)
        : base(options)
    {
    }

    public DbSet<CellarDevice> Devices => Set<CellarDevice>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CellarDevice>(entity =>
        {
            entity.HasKey(device => device.Id);

            entity.Property(device => device.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(device => device.Status)
                .HasMaxLength(50)
                .HasDefaultValue("Offline");

            entity.Property(device => device.Temperature)
                .HasPrecision(5, 2);

            entity.Property(device => device.Humidity)
                .HasPrecision(5, 2);

            entity.Ignore(device => device.IsEnabled);
        });
    }
}
