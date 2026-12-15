
using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;
using VeterinerKlinigiRandevuTakip.Services;

namespace VeterinerKlinigiRandevuTakip.Mcp;

[McpServerToolType]
public sealed class VeterinaryClinicMcpTools
{
    private readonly IVeterinaryClinicService _service;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VeterinaryClinicMcpTools(
        IVeterinaryClinicService service,
        IHttpContextAccessor httpContextAccessor)
    {
        _service = service;
        _httpContextAccessor = httpContextAccessor;
    }

    private string? GetCurrentOwnerId()
    {
        return _httpContextAccessor.HttpContext?
            .User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    [McpServerTool(Name = "get_available_slots", ReadOnly = true)]
    [AllowAnonymous]
    [Description("Gets available veterinarians and appointment times for a selected service and date.")]
    public async Task<string> GetAvailableSlotsAsync(
        [Description("The service ID.")]
        int serviceId,

        [Description("The date in yyyy-MM-dd format.")]
        string date,

        CancellationToken cancellationToken)
    {
        if (!DateOnly.TryParseExact(
            date,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsedDate))
        {
            return "Invalid date. Use yyyy-MM-dd.";
        }

        var slots = await _service.GetAvailableSlotsAsync(
            serviceId,
            parsedDate,
            cancellationToken);

        return JsonSerializer.Serialize(slots);
    }

    [McpServerTool(Name = "get_vaccination_schedule", ReadOnly = true)]
    [AllowAnonymous]
    [Description("Gets the vaccination history and upcoming vaccine doses for the authenticated user's pet.")]
    public async Task<string> GetVaccinationScheduleAsync(
        [Description("The pet's name.")]
        string petName,

        CancellationToken cancellationToken)
    {
        string? ownerId = GetCurrentOwnerId();

        if (string.IsNullOrEmpty(ownerId))
            return "Authentication required.";

        var schedule = await _service.GetVaccinationScheduleAsync(
            petName,
            ownerId,
            cancellationToken);

        return JsonSerializer.Serialize(schedule);
    }

    [McpServerTool(
        Name = "create_appointment",
        Destructive = false)]
    [AllowAnonymous]
    [Description("Creates a new appointment for the authenticated user's pet. The appointment starts with Pending status.")]
    public async Task<string> CreateAppointmentAsync(
        [Description("The pet ID.")]
        int petId,

        [Description("The veterinarian ID.")]
        int veterinarianId,

        [Description("The service ID.")]
        int serviceId,

        [Description("The appointment date and time in ISO format, for example 2026-12-20T10:30:00.")]
        string appointmentDate,

        CancellationToken cancellationToken)
    {
        string? ownerId = GetCurrentOwnerId();

        if (string.IsNullOrEmpty(ownerId))
            return "Authentication required.";

        if (!DateTime.TryParse(
            appointmentDate,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out var parsedDate))
        {
            return "Invalid appointment date.";
        }

        var result = await _service.CreateAppointmentAsync(
            ownerId,
            petId,
            veterinarianId,
            serviceId,
            parsedDate,
            cancellationToken);

        return JsonSerializer.Serialize(result);
    }
}
