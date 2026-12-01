using WineCellar.Domain.Enums;
using WineCellar.Services.DTOs;

namespace WineCellar.API.Validation;

public interface IRequestValidator<in T>
{
    Dictionary<string, string[]> Validate(T instance);
}

public sealed class CreateDeviceRequestValidator : IRequestValidator<CreateDeviceRequest>
{
    public Dictionary<string, string[]> Validate(CreateDeviceRequest request)
    {
        return DeviceValidationRules.ValidateDeviceFields(
            request.Name,
            request.Type,
            request.Temperature,
            request.Humidity);
    }
}

public sealed class UpdateDeviceRequestValidator : IRequestValidator<UpdateDeviceRequest>
{
    public Dictionary<string, string[]> Validate(UpdateDeviceRequest request)
    {
        return DeviceValidationRules.ValidateDeviceFields(
            request.Name,
            request.Type,
            request.Temperature,
            request.Humidity);
    }
}

public sealed class SetDeviceStatusRequestValidator : IRequestValidator<SetDeviceStatusRequest>
{
    private static readonly string[] AllowedStatuses = { "Online", "Offline", "Maintenance" };

    public Dictionary<string, string[]> Validate(SetDeviceStatusRequest request)
    {
        var errors = new Dictionary<string, List<string>>();

        if (string.IsNullOrWhiteSpace(request.Status))
        {
            AddError(errors, nameof(request.Status), "Стан пристрою є обов'язковим.");
        }
        else if (!AllowedStatuses.Contains(request.Status.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            AddError(errors, nameof(request.Status), "Вказано недопустимий стан пристрою. Допустимі значення: Online, Offline, Maintenance.");
        }

        return errors.ToDictionary(k => k.Key, v => v.Value.ToArray());
    }

    private static void AddError(Dictionary<string, List<string>> errors, string key, string message)
    {
        if (!errors.TryGetValue(key, out var list))
        {
            list = new List<string>();
            errors[key] = list;
        }
        list.Add(message);
    }
}

internal static class DeviceValidationRules
{
    public static Dictionary<string, string[]> ValidateDeviceFields(
        string name,
        DeviceType type,
        decimal? temperature,
        decimal? humidity)
    {
        var errors = new Dictionary<string, List<string>>();

        if (string.IsNullOrWhiteSpace(name))
        {
            AddError(errors, nameof(CreateDeviceRequest.Name), "Назва пристрою є обов'язковою.");
        }
        else if (name.Trim().Length > 100)
        {
            AddError(errors, nameof(CreateDeviceRequest.Name), "Назва пристрою не може перевищувати 100 символів.");
        }

        if (!Enum.IsDefined(type))
        {
            AddError(errors, nameof(CreateDeviceRequest.Type), "Вказано недопустимий тип пристрою.");
        }

        if (temperature.HasValue && (temperature.Value < -50m || temperature.Value > 100m))
        {
            AddError(errors, nameof(CreateDeviceRequest.Temperature), "Температура має бути в діапазоні від -50 до 100.");
        }

        if (humidity.HasValue && (humidity.Value < 0m || humidity.Value > 100m))
        {
            AddError(errors, nameof(CreateDeviceRequest.Humidity), "Вологість має бути в діапазоні від 0 до 100.");
        }

        return errors.ToDictionary(k => k.Key, v => v.Value.ToArray());
    }

    private static void AddError(Dictionary<string, List<string>> errors, string key, string message)
    {
        if (!errors.TryGetValue(key, out var list))
        {
            list = new List<string>();
            errors[key] = list;
        }
        list.Add(message);
    }
}
