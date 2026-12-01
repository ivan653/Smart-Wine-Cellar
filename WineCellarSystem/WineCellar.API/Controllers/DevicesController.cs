using Microsoft.AspNetCore.Mvc;
using WineCellar.API.Validation;
using WineCellar.Services.DTOs;
using WineCellar.Services.Interfaces;

namespace WineCellar.API.Controllers;

/// <summary>
/// Контролер для керування обладнанням системи «Винний погріб».
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class DevicesController : ControllerBase
{
    private readonly IDeviceService _deviceService;
    private readonly IRequestValidator<CreateDeviceRequest> _createValidator;
    private readonly IRequestValidator<UpdateDeviceRequest> _updateValidator;
    private readonly IRequestValidator<SetDeviceStatusRequest> _statusValidator;

    public DevicesController(
        IDeviceService deviceService,
        IRequestValidator<CreateDeviceRequest> createValidator,
        IRequestValidator<UpdateDeviceRequest> updateValidator,
        IRequestValidator<SetDeviceStatusRequest> statusValidator)
    {
        _deviceService = deviceService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _statusValidator = statusValidator;
    }

    /// <summary>
    /// Повертає список усього обладнання винного погребу з можливістю фільтрації за назвою.
    /// </summary>
    /// <param name="name">Необов'язковий фрагмент назви пристрою для пошуку.</param>
    /// <returns>Список об'єктів DeviceDto зі статусом 200 OK.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<DeviceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<DeviceDto>>> GetAll([FromQuery] string? name)
    {
        var devices = await _deviceService.SearchDevicesAsync(name ?? string.Empty);
        return Ok(devices);
    }

    /// <summary>
    /// Повертає детальну інформацію про пристрій погребу за його унікальним ідентифікатором.
    /// </summary>
    /// <param name="id">Унікальний ідентифікатор пристрою (GUID).</param>
    /// <returns>Дані пристрою (200 OK) або 404 Not Found, якщо пристрій не знайдено.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DeviceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeviceDto>> GetById(Guid id)
    {
        var device = await _deviceService.GetDeviceDetailsAsync(id);
        if (device is null)
        {
            return NotFound();
        }

        return Ok(device);
    }

    /// <summary>
    /// Реєструє новий пристрій у системі «Винний погріб».
    /// </summary>
    /// <param name="request">Модель із назвою, типом та опціональними показниками мікроклімату.</param>
    /// <returns>Створений пристрій зі статусом 201 Created або 400 Bad Request у разі помилок валідації.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(DeviceDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DeviceDto>> Create([FromBody] CreateDeviceRequest request)
    {
        var errors = _createValidator.Validate(request);
        if (errors.Count > 0)
        {
            return ValidationProblem(new ValidationProblemDetails(errors));
        }

        var newDevice = await _deviceService.CreateDeviceAsync(request);
        return CreatedAtAction(
            nameof(GetById),
            new { id = newDevice.Id },
            newDevice);
    }

    /// <summary>
    /// Повністю оновлює основні редаговані дані пристрою за ідентифікатором.
    /// </summary>
    /// <param name="id">Унікальний ідентифікатор пристрою (GUID).</param>
    /// <param name="request">Нові дані пристрою.</param>
    /// <returns>Оновлений пристрій (200 OK), 400 Bad Request або 404 Not Found.</returns>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(DeviceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeviceDto>> Update(
        Guid id,
        [FromBody] UpdateDeviceRequest request)
    {
        var errors = _updateValidator.Validate(request);
        if (errors.Count > 0)
        {
            return ValidationProblem(new ValidationProblemDetails(errors));
        }

        var updatedDevice = await _deviceService.UpdateDeviceAsync(id, request);
        if (updatedDevice is null)
        {
            return NotFound();
        }

        return Ok(updatedDevice);
    }

    /// <summary>
    /// Оновлює статус роботи пристрою у винному погребі (Online, Offline, Maintenance).
    /// </summary>
    /// <param name="id">Унікальний ідентифікатор пристрою (GUID).</param>
    /// <param name="request">Об'єкт із бажаним станом (Status).</param>
    /// <returns>Повертає 204 No Content у разі успіху, 400 Bad Request або 404 Not Found.</returns>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetStatus(
        Guid id,
        [FromBody] SetDeviceStatusRequest request)
    {
        var errors = _statusValidator.Validate(request);
        if (errors.Count > 0)
        {
            return ValidationProblem(new ValidationProblemDetails(errors));
        }

        var result = await _deviceService.SetDeviceStateAsync(id, request.Status.Trim());
        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }

    /// <summary>
    /// Видаляє пристрій із системи за його ідентифікатором.
    /// </summary>
    /// <param name="id">Унікальний ідентифікатор пристрою (GUID).</param>
    /// <returns>Повертає 204 No Content у разі успішного видалення або 404 Not Found.</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deleted = await _deviceService.DeleteDeviceAsync(id);
        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
