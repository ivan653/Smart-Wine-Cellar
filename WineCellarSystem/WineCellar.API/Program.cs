using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using WineCellar.API.Health;
using WineCellar.API.Middleware;
using WineCellar.API.OpenApi;
using WineCellar.API.Validation;
using WineCellar.Domain.Entities;
using WineCellar.Domain.Enums;
using WineCellar.Domain.Interfaces;
using WineCellar.Infrastructure.Data;
using WineCellar.Infrastructure.Repositories;
using WineCellar.Services.DTOs;
using WineCellar.Services.Interfaces;
using WineCellar.Services.Services;

var builder = WebApplication.CreateBuilder(args);

// Контролери та серіалізація enum у текстовому форматі
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

// Налаштування CORS для доступу клієнтських застосунків у хмарному середовищі
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Валідатори запитів API через DI
builder.Services.AddScoped<IRequestValidator<CreateDeviceRequest>, CreateDeviceRequestValidator>();
builder.Services.AddScoped<IRequestValidator<UpdateDeviceRequest>, UpdateDeviceRequestValidator>();
builder.Services.AddScoped<IRequestValidator<SetDeviceStatusRequest>, SetDeviceStatusRequestValidator>();

// OpenAPI / Swagger
builder.Services.AddWineCellarSwagger();

// Підключення до БД: локально SQLite, у хмарі (Render / PostgreSQL) — Npgsql
var rawConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? "Data Source=winecellar.db";

builder.Services.AddDbContext<WineCellarDbContext>(options =>
{
    if (IsPostgresConnection(rawConnectionString))
    {
        var npgsqlConn = NormalizePostgresConnectionString(rawConnectionString);
        options.UseNpgsql(npgsqlConn);
    }
    else
    {
        options.UseSqlite(rawConnectionString);
    }

    if (builder.Environment.IsDevelopment())
    {
        options.LogTo(Console.WriteLine, LogLevel.Information);
    }
});

// Реєстрація EF Core репозиторію та сервісу
builder.Services.AddScoped<IDeviceRepository, EfDeviceRepository>();
builder.Services.AddScoped<IDeviceService, DeviceService>();

// Перевірка стану застосунку та БД (Health Checks)
builder.Services.AddHealthChecks()
    .AddCheck<StorageHealthCheck>("database", tags: new[] { "ready" });

var app = builder.Build();

// Централізована обробка непередбачених винятків
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Автоматичне застосування міграцій/схеми та початкове наповнення БД під час запуску
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<WineCellarDbContext>();
    if (IsPostgresConnection(rawConnectionString))
    {
        await dbContext.Database.EnsureCreatedAsync();
        app.Logger.LogInformation("Схему PostgreSQL (Entity Framework Core) перевірено та ініціалізовано.");
    }
    else
    {
        var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync();
        if (pendingMigrations.Any())
        {
            await dbContext.Database.MigrateAsync();
            app.Logger.LogInformation("Міграції Entity Framework Core успішно застосовано.");
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync();
        }
    }

    var repository = scope.ServiceProvider.GetRequiredService<IDeviceRepository>();
    var existing = await repository.GetAllAsync();
    if (!existing.Any())
    {
        var coolingUnit = new CellarDevice("Кліматична установка охолодження", DeviceType.Actuator, 12.2m, 68.5m);
        coolingUnit.Activate();

        await repository.AddAsync(coolingUnit);
        await repository.AddAsync(new CellarDevice("Датчик температури та вологості стелажа №1", DeviceType.Sensor, 12.5m, 70.0m));
        await repository.AddAsync(new CellarDevice("Ультразвуковий зволожувач повітря", DeviceType.Actuator, null, 69.0m));
    }
}

app.Logger.LogInformation(
    "Застосунок WineCellar.API запущено у середовищі {Environment}.",
    app.Environment.EnvironmentName);

app.UseCors("AllowFrontend");
app.UseWineCellarSwagger();
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString()
            })
        });
    }
});

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

app.MapControllers();

app.Run();

static bool IsPostgresConnection(string conn) =>
    conn.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
    conn.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) ||
    conn.Contains("Host=", StringComparison.OrdinalIgnoreCase);

static string NormalizePostgresConnectionString(string conn)
{
    if (!conn.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
        !conn.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        return conn;
    }

    var uri = new Uri(conn);
    var userInfo = uri.UserInfo.Split(':', 2);
    var user = Uri.UnescapeDataString(userInfo[0]);
    var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
    var database = uri.AbsolutePath.TrimStart('/');
    var port = uri.Port > 0 ? uri.Port : 5432;

    return $"Host={uri.Host};Port={port};Database={database};Username={user};Password={password};SSL Mode=Require;Trust Server Certificate=true";
}
