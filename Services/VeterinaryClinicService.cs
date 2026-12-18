
using System.Data;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Services;

public sealed record AvailableSlotDto(
    int VeterinarianId,
    string VeterinarianName,
    DateTime Start,
    DateTime End,
    int DurationMinutes,
    decimal Price);

public sealed record VaccineScheduleItem(
    int Id,
    string PetName,
    string VaccineName,
    DateTime DateAdministered,
    DateTime NextDoseDate,
    string NextDoseStatus);

public sealed record VaccineScheduleResult(
    bool PetFound,
    IReadOnlyList<VaccineScheduleItem> Records);

public sealed record AppointmentOperationResult(
    bool Success,
    string Message,
    int? AppointmentId = null);

public interface IVeterinaryClinicService
{
    Task<IReadOnlyList<AvailableSlotDto>> GetAvailableSlotsAsync(
        int serviceId,
        DateOnly date,
        CancellationToken cancellationToken = default);

    Task<VaccineScheduleResult> GetVaccinationScheduleAsync(
        string petName,
        string ownerId,
        CancellationToken cancellationToken = default);

    Task<AppointmentOperationResult> CreateAppointmentAsync(
        string ownerId,
        int petId,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDate,
        CancellationToken cancellationToken = default);

    Task<AppointmentOperationResult> UpdateAppointmentAsync(
        string ownerId,
        int appointmentId,
        int petId,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDate,
        CancellationToken cancellationToken = default);

    Task<AppointmentOperationResult> CancelAppointmentAsync(
        string ownerId,
        int appointmentId,
        CancellationToken cancellationToken = default);
}

public sealed class VeterinaryClinicService : IVeterinaryClinicService
{
    private readonly ApplicationDbContext _context;

    public VeterinaryClinicService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<AvailableSlotDto>> GetAvailableSlotsAsync(
        int serviceId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(
                s => s.Id == serviceId && s.IsActive,
                cancellationToken);

        if (service == null || service.DurationMinutes <= 0)
            return [];

        bool clinicActive = await _context.Clinics.AnyAsync(
            c => c.Id == service.ClinicId && c.IsActive,
            cancellationToken);

        if (!clinicActive)
            return [];

        var workingHour = await _context.ClinicWorkingHours
            .AsNoTracking()
            .FirstOrDefaultAsync(
                h => h.ClinicId == service.ClinicId &&
                     h.DayOfWeek == date.DayOfWeek,
                cancellationToken);

        if (workingHour == null || workingHour.IsClosed)
            return [];

        var veterinarians = await _context.VeterinarianServices
            .Where(vs =>
                vs.ServiceId == serviceId &&
                vs.Veterinarian != null &&
                vs.Veterinarian.IsActive &&
                vs.Veterinarian.ClinicId == service.ClinicId)
            .Select(vs => vs.Veterinarian!)
            .Distinct()
            .OrderBy(v => v.FullName)
            .ToListAsync(cancellationToken);

        var result = new List<AvailableSlotDto>();
        DateTime dayStart = date.ToDateTime(TimeOnly.MinValue);

        foreach (var veterinarian in veterinarians)
        {
            var availability = await _context.VeterinarianAvailabilities
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    a => a.VeterinarianId == veterinarian.Id &&
                         a.DayOfWeek == date.DayOfWeek,
                    cancellationToken);

            if (availability == null || !availability.IsAvailable)
                continue;

            TimeOnly startTime =
                workingHour.OpeningTime >= availability.StartTime
                    ? workingHour.OpeningTime
                    : availability.StartTime;

            TimeOnly endTime =
                workingHour.ClosingTime <= availability.EndTime
                    ? workingHour.ClosingTime
                    : availability.EndTime;

            if (startTime >= endTime)
                continue;

            DateTime current = dayStart.Add(startTime.ToTimeSpan());
            DateTime limit = dayStart.Add(endTime.ToTimeSpan());

            while (current.AddMinutes(service.DurationMinutes) <= limit)
            {
                DateTime end = current.AddMinutes(service.DurationMinutes);

                if (current > DateTime.Now &&
                    !await HasAppointmentConflictAsync(
                        veterinarian.Id,
                        current,
                        end,
                        null,
                        cancellationToken))
                {
                    result.Add(new AvailableSlotDto(
                        veterinarian.Id,
                        veterinarian.FullName,
                        current,
                        end,
                        service.DurationMinutes,
                        service.Price));
                }

                current = current.AddMinutes(service.DurationMinutes);
            }
        }

        return result;
    }

    public async Task<VaccineScheduleResult> GetVaccinationScheduleAsync(
        string petName,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(petName))
            return new(false, []);

        string normalizedName = petName.Trim().ToLowerInvariant();

        var pets = await _context.Pets
            .AsNoTracking()
            .Where(p =>
                p.OwnerId == ownerId &&
                p.Name.ToLower() == normalizedName)
            .Select(p => new { p.Id, p.Name })
            .ToListAsync(cancellationToken);

        if (pets.Count == 0)
            return new(false, []);

        var petIds = pets.Select(p => p.Id).ToList();

        var records = await _context.VaccineRecords
            .AsNoTracking()
            .Where(r => petIds.Contains(r.PetId))
            .OrderBy(r => r.NextDoseDate)
            .Select(r => new
            {
                r.Id,
                r.PetId,
                r.VaccineName,
                r.DateAdministered,
                r.NextDoseDate
            })
            .ToListAsync(cancellationToken);

        var petNames = pets.ToDictionary(p => p.Id, p => p.Name);
        DateTime today = DateTime.Today;

        var items = records.Select(r => new VaccineScheduleItem(
            r.Id,
            petNames[r.PetId],
            r.VaccineName,
            r.DateAdministered,
            r.NextDoseDate,
            r.NextDoseDate.Date < today
                ? "Overdue"
                : r.NextDoseDate.Date == today
                    ? "Due Today"
                    : "Scheduled"))
            .ToList();

        return new(true, items);
    }

    public async Task<AppointmentOperationResult> CreateAppointmentAsync(
        string ownerId,
        int petId,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDate,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var validation = await ValidateBookingAsync(
            ownerId,
            petId,
            veterinarianId,
            serviceId,
            appointmentDate,
            null,
            cancellationToken);

        if (validation.Error != null || validation.Service == null)
            return new(false, validation.Error ?? "Invalid appointment details.");

        var appointment = new Appointment
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            ServiceId = serviceId,
            AppointmentDate = appointmentDate,
            DurationMinutes = validation.Service.DurationMinutes,
            Price = validation.Service.Price,
            Status = "Pending"
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new(
            true,
            "Appointment created successfully and is awaiting confirmation.",
            appointment.Id);
    }

    public async Task<AppointmentOperationResult> UpdateAppointmentAsync(
        string ownerId,
        int appointmentId,
        int petId,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDate,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(
                a => a.Id == appointmentId &&
                     a.Pet != null &&
                     a.Pet.OwnerId == ownerId,
                cancellationToken);

        if (appointment == null)
            return new(false, "Appointment not found.");

        if (appointment.Status != "Pending" &&
            appointment.Status != "Confirmed")
        {
            return new(
                false,
                "Only pending or confirmed appointments can be edited.",
                appointment.Id);
        }

        var validation = await ValidateBookingAsync(
            ownerId,
            petId,
            veterinarianId,
            serviceId,
            appointmentDate,
            appointment.Id,
            cancellationToken);

        if (validation.Error != null || validation.Service == null)
        {
            return new(
                false,
                validation.Error ?? "Invalid appointment details.",
                appointment.Id);
        }

        appointment.PetId = petId;
        appointment.VeterinarianId = veterinarianId;
        appointment.ServiceId = serviceId;
        appointment.AppointmentDate = appointmentDate;
        appointment.DurationMinutes = validation.Service.DurationMinutes;
        appointment.Price = validation.Service.Price;

        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return new(true, "Appointment updated successfully.", appointment.Id);
    }

    public async Task<AppointmentOperationResult> CancelAppointmentAsync(
        string ownerId,
        int appointmentId,
        CancellationToken cancellationToken = default)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(
                a => a.Id == appointmentId &&
                     a.Pet != null &&
                     a.Pet.OwnerId == ownerId,
                cancellationToken);

        if (appointment == null)
            return new(false, "Appointment not found.");

        if (appointment.Status != "Pending" &&
            appointment.Status != "Confirmed")
        {
            return new(
                false,
                "Only pending or confirmed appointments can be cancelled.",
                appointment.Id);
        }

        appointment.Status = "Cancelled";
        await _context.SaveChangesAsync(cancellationToken);

        return new(
            true,
            "Appointment cancelled successfully.",
            appointment.Id);
    }

    private async Task<(Service? Service, string? Error)> ValidateBookingAsync(
        string ownerId,
        int petId,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDate,
        int? excludedAppointmentId,
        CancellationToken cancellationToken)
    {
        bool ownsPet = await _context.Pets.AnyAsync(
            p => p.Id == petId && p.OwnerId == ownerId,
            cancellationToken);

        if (!ownsPet)
            return (null, "The pet does not belong to this user.");

        if (appointmentDate <= DateTime.Now)
            return (null, "Appointment date must be in the future.");

        var veterinarian = await _context.Veterinarians
            .FirstOrDefaultAsync(
                v => v.Id == veterinarianId && v.IsActive,
                cancellationToken);

        if (veterinarian == null)
            return (null, "Veterinarian not found or inactive.");

        var service = await _context.Services
            .FirstOrDefaultAsync(
                s => s.Id == serviceId && s.IsActive,
                cancellationToken);

        if (service == null || service.DurationMinutes <= 0)
            return (null, "Service not found or invalid.");

        if (veterinarian.ClinicId != service.ClinicId)
            return (null, "Veterinarian and service must belong to the same clinic.");

        bool clinicActive = await _context.Clinics.AnyAsync(
            c => c.Id == service.ClinicId && c.IsActive,
            cancellationToken);

        if (!clinicActive)
            return (null, "The selected clinic is inactive.");

        bool canPerformService = await _context.VeterinarianServices.AnyAsync(
            vs => vs.VeterinarianId == veterinarianId &&
                  vs.ServiceId == serviceId,
            cancellationToken);

        if (!canPerformService)
            return (null, "Veterinarian does not provide this service.");

        string? slotError = await ValidateSlotAsync(
            veterinarian,
            service,
            appointmentDate,
            excludedAppointmentId,
            cancellationToken);

        if (slotError != null)
            return (null, slotError);

        return (service, null);
    }

    private async Task<string?> ValidateSlotAsync(
        Veterinarian veterinarian,
        Service service,
        DateTime start,
        int? excludedAppointmentId,
        CancellationToken cancellationToken)
    {
        if (service.DurationMinutes <= 0 ||
            start > DateTime.MaxValue.AddMinutes(-service.DurationMinutes))
        {
            return "Invalid appointment date or service duration.";
        }

        DateTime end = start.AddMinutes(service.DurationMinutes);

        if (end.Date != start.Date)
            return "Appointment cannot extend beyond the selected day.";

        var workingHour = await _context.ClinicWorkingHours
            .AsNoTracking()
            .FirstOrDefaultAsync(
                h => h.ClinicId == service.ClinicId &&
                     h.DayOfWeek == start.DayOfWeek,
                cancellationToken);

        if (workingHour == null || workingHour.IsClosed)
            return "The clinic is closed or has no configured working hours.";

        TimeOnly startTime = TimeOnly.FromDateTime(start);
        TimeOnly endTime = TimeOnly.FromDateTime(end);

        if (startTime < workingHour.OpeningTime ||
            endTime > workingHour.ClosingTime)
        {
            return "Appointment is outside clinic working hours.";
        }

        var availability = await _context.VeterinarianAvailabilities
            .AsNoTracking()
            .FirstOrDefaultAsync(
                a => a.VeterinarianId == veterinarian.Id &&
                     a.DayOfWeek == start.DayOfWeek,
                cancellationToken);

        if (availability == null || !availability.IsAvailable)
            return "Veterinarian is unavailable on this day.";

        if (startTime < availability.StartTime ||
            endTime > availability.EndTime)
        {
            return "Appointment is outside veterinarian availability.";
        }

        bool conflict = await HasAppointmentConflictAsync(
            veterinarian.Id,
            start,
            end,
            excludedAppointmentId,
            cancellationToken);

        if (conflict)
        {
            return "This veterinarian already has an appointment during this time.";
        }

        return null;
    }

    private async Task<bool> HasAppointmentConflictAsync(
        int veterinarianId,
        DateTime start,
        DateTime end,
        int? excludedAppointmentId,
        CancellationToken cancellationToken)
    {
        var existingAppointments = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.VeterinarianId == veterinarianId &&
                a.Status != "Cancelled" &&
                a.Status != "Rejected" &&
                (!excludedAppointmentId.HasValue ||
                 a.Id != excludedAppointmentId.Value) &&
                a.AppointmentDate < end &&
                a.AppointmentDate >= start.AddDays(-1))
            .Select(a => new
            {
                a.AppointmentDate,
                a.DurationMinutes
            })
            .ToListAsync(cancellationToken);

        return existingAppointments.Any(a =>
            a.AppointmentDate.AddMinutes(a.DurationMinutes) > start);
    }
}
