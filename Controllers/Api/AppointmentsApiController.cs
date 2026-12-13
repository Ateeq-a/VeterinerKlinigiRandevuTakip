
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Controllers.Api
{
    public class SaveAppointmentApiRequest
    {
        [Range(1, int.MaxValue)]
        public int PetId { get; set; }

        [Range(1, int.MaxValue)]
        public int VeterinarianId { get; set; }

        [Range(1, int.MaxValue)]
        public int ServiceId { get; set; }

        public DateTime AppointmentDate { get; set; }
    }

    [ApiController]
    [Authorize]
    [Route("api/appointments")]
    public class AppointmentsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AppointmentsApiController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        private string? GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        private async Task<(Service? Service, bool IsValid)>
            ValidateBookingAsync(
                SaveAppointmentApiRequest request,
                string userId,
                int? excludedAppointmentId = null)
        {
            // 1. Pet ownership.
            bool ownsPet = await _context.Pets.AnyAsync(p =>
                p.Id == request.PetId &&
                p.OwnerId == userId);

            if (!ownsPet)
            {
                ModelState.AddModelError(
                    nameof(request.PetId),
                    "Please select one of your own pets.");
            }

            // 2. Active veterinarian.
            var veterinarian = await _context.Veterinarians
                .FirstOrDefaultAsync(v =>
                    v.Id == request.VeterinarianId &&
                    v.IsActive);

            if (veterinarian == null)
            {
                ModelState.AddModelError(
                    nameof(request.VeterinarianId),
                    "Please select an active veterinarian.");
            }

            // 3. Active service.
            var service = await _context.Services
                .FirstOrDefaultAsync(s =>
                    s.Id == request.ServiceId &&
                    s.IsActive);

            if (service == null)
            {
                ModelState.AddModelError(
                    nameof(request.ServiceId),
                    "Please select an active service.");
            }

            // 4. Future date and time.
            bool isFuture =
                request.AppointmentDate > DateTime.Now;

            if (!isFuture)
            {
                ModelState.AddModelError(
                    nameof(request.AppointmentDate),
                    "Please select a future appointment date and time.");
            }

            if (veterinarian == null || service == null)
            {
                return (service, false);
            }

            if (service.DurationMinutes <= 0)
            {
                ModelState.AddModelError(
                    nameof(request.ServiceId),
                    "The service duration is invalid.");

                return (service, false);
            }

            // 5. Same clinic.
            if (veterinarian.ClinicId != service.ClinicId)
            {
                ModelState.AddModelError(
                    nameof(request.ServiceId),
                    "The service and veterinarian must belong to the same clinic.");

                return (service, false);
            }

            int clinicId = service.ClinicId;

            bool clinicIsActive = await _context.Clinics
                .AnyAsync(c =>
                    c.Id == clinicId &&
                    c.IsActive);

            if (!clinicIsActive)
            {
                ModelState.AddModelError(
                    nameof(request.ServiceId),
                    "The selected clinic is not active.");

                return (service, false);
            }

            // 6. Veterinarian provides this service.
            bool canPerformService = await _context
                .VeterinarianServices
                .AnyAsync(vs =>
                    vs.VeterinarianId == veterinarian.Id &&
                    vs.ServiceId == service.Id);

            if (!canPerformService)
            {
                ModelState.AddModelError(
                    nameof(request.ServiceId),
                    "The selected veterinarian does not provide this service.");
            }

            if (!isFuture)
            {
                return (service, false);
            }

            DateTime start = request.AppointmentDate;

            // Avoid an invalid date-time overflow.
            if (start > DateTime.MaxValue.AddMinutes(
                    -service.DurationMinutes))
            {
                ModelState.AddModelError(
                    nameof(request.AppointmentDate),
                    "The appointment date is outside the supported range.");

                return (service, false);
            }

            DateTime end = start.AddMinutes(
                service.DurationMinutes);

            TimeOnly startTime =
                TimeOnly.FromDateTime(start);

            TimeOnly endTime =
                TimeOnly.FromDateTime(end);

            // 7. Clinic working hours.
            var workingHour = await _context.ClinicWorkingHours
                .AsNoTracking()
                .FirstOrDefaultAsync(h =>
                    h.ClinicId == clinicId &&
                    h.DayOfWeek == start.DayOfWeek);

            if (workingHour == null)
            {
                ModelState.AddModelError(
                    nameof(request.AppointmentDate),
                    "No clinic working hours are configured for the selected day.");
            }
            else if (workingHour.IsClosed)
            {
                ModelState.AddModelError(
                    nameof(request.AppointmentDate),
                    "The clinic is closed on the selected day.");
            }
            else
            {
                bool outsideClinicHours =
                    end.Date != start.Date ||
                    startTime < workingHour.OpeningTime ||
                    endTime > workingHour.ClosingTime;

                if (outsideClinicHours)
                {
                    ModelState.AddModelError(
                        nameof(request.AppointmentDate),
                        $"The appointment must start and finish within clinic working hours ({workingHour.OpeningTime:HH:mm} - {workingHour.ClosingTime:HH:mm}).");
                }
            }

            // 8. Veterinarian availability.
            var availability = await _context
                .VeterinarianAvailabilities
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.VeterinarianId == veterinarian.Id &&
                    a.DayOfWeek == start.DayOfWeek);

            if (availability == null)
            {
                ModelState.AddModelError(
                    nameof(request.AppointmentDate),
                    "No availability is configured for this veterinarian on the selected day.");
            }
            else if (!availability.IsAvailable)
            {
                ModelState.AddModelError(
                    nameof(request.AppointmentDate),
                    "The veterinarian is unavailable on the selected day.");
            }
            else
            {
                bool outsideVeterinarianHours =
                    end.Date != start.Date ||
                    startTime < availability.StartTime ||
                    endTime > availability.EndTime;

                if (outsideVeterinarianHours)
                {
                    ModelState.AddModelError(
                        nameof(request.AppointmentDate),
                        $"The appointment must start and finish within veterinarian availability ({availability.StartTime:HH:mm} - {availability.EndTime:HH:mm}).");
                }
            }

            // 9. Overlapping appointments.
            var existingAppointments =
                await _context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.VeterinarianId == veterinarian.Id &&
                    (!excludedAppointmentId.HasValue ||
                     a.Id != excludedAppointmentId.Value) &&
                    a.Status != "Cancelled" &&
                    a.AppointmentDate < end &&
                    a.AppointmentDate >= start.AddDays(-1))
                .Select(a => new
                {
                    a.AppointmentDate,
                    a.DurationMinutes
                })
                .ToListAsync();

            bool hasConflict = existingAppointments.Any(a =>
                a.AppointmentDate.AddMinutes(a.DurationMinutes)
                > start);

            if (hasConflict)
            {
                ModelState.AddModelError(
                    nameof(request.AppointmentDate),
                    "This veterinarian already has an appointment during the selected time.");
            }

            return (service, ModelState.IsValid);
        }

        // GET: api/appointments
        [HttpGet]
        public async Task<IActionResult> GetAppointments()
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var appointments = await _context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.Pet != null &&
                    a.Pet.OwnerId == userId)
                .OrderByDescending(a => a.AppointmentDate)
                .Select(a => new
                {
                    a.Id,
                    a.PetId,
                    PetName = a.Pet!.Name,
                    a.VeterinarianId,
                    VeterinarianName = a.Veterinarian != null
                        ? a.Veterinarian.FullName
                        : "Unknown",
                    a.ServiceId,
                    ServiceName = a.Service != null
                        ? a.Service.Name
                        : "Unknown",
                    a.AppointmentDate,
                    a.DurationMinutes,
                    a.Price,
                    a.Status,
                    a.ExaminationNote
                })
                .ToListAsync();

            return Ok(appointments);
        }

        // GET: api/appointments/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetAppointment(int id)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var appointment = await _context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.Id == id &&
                    a.Pet != null &&
                    a.Pet.OwnerId == userId)
                .Select(a => new
                {
                    a.Id,
                    a.PetId,
                    PetName = a.Pet!.Name,
                    a.VeterinarianId,
                    VeterinarianName = a.Veterinarian != null
                        ? a.Veterinarian.FullName
                        : "Unknown",
                    a.ServiceId,
                    ServiceName = a.Service != null
                        ? a.Service.Name
                        : "Unknown",
                    a.AppointmentDate,
                    a.DurationMinutes,
                    a.Price,
                    a.Status,
                    a.ExaminationNote
                })
                .FirstOrDefaultAsync();

            if (appointment == null)
                return NotFound(new
                {
                    message = "Appointment not found."
                });

            return Ok(appointment);
        }

        // POST: api/appointments
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAppointment(
            [FromBody] SaveAppointmentApiRequest request)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var validation =
                await ValidateBookingAsync(request, userId);

            if (!validation.IsValid || validation.Service == null)
                return ValidationProblem(ModelState);

            var service = validation.Service;

            var appointment = new Appointment
            {
                PetId = request.PetId,
                VeterinarianId = request.VeterinarianId,
                ServiceId = request.ServiceId,
                AppointmentDate = request.AppointmentDate,
                DurationMinutes = service.DurationMinutes,
                Price = service.Price,
                Status = "Pending"
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetAppointment),
                new { id = appointment.Id },
                new
                {
                    appointment.Id,
                    appointment.PetId,
                    appointment.VeterinarianId,
                    appointment.ServiceId,
                    appointment.AppointmentDate,
                    appointment.DurationMinutes,
                    appointment.Price,
                    appointment.Status
                });
        }

        // PUT: api/appointments/5
        [HttpPut("{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAppointment(
            int id,
            [FromBody] SaveAppointmentApiRequest request)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.Pet != null &&
                    a.Pet.OwnerId == userId);

            if (appointment == null)
                return NotFound(new
                {
                    message = "Appointment not found."
                });

            if (appointment.Status != "Pending" &&
                appointment.Status != "Confirmed")
            {
                return Conflict(new
                {
                    message =
                        "Only pending or confirmed appointments can be edited."
                });
            }

            var validation = await ValidateBookingAsync(
                request,
                userId,
                appointment.Id);

            if (!validation.IsValid || validation.Service == null)
                return ValidationProblem(ModelState);

            var service = validation.Service;

            appointment.PetId = request.PetId;
            appointment.VeterinarianId = request.VeterinarianId;
            appointment.ServiceId = request.ServiceId;
            appointment.AppointmentDate = request.AppointmentDate;
            appointment.DurationMinutes = service.DurationMinutes;
            appointment.Price = service.Price;

            // Status and ExaminationNote remain unchanged.
            await _context.SaveChangesAsync();

            return Ok(new
            {
                appointment.Id,
                appointment.PetId,
                appointment.VeterinarianId,
                appointment.ServiceId,
                appointment.AppointmentDate,
                appointment.DurationMinutes,
                appointment.Price,
                appointment.Status
            });
        }

        // DELETE: api/appointments/5
        // Cancels the appointment instead of deleting it.
        [HttpDelete("{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAppointment(int id)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.Pet != null &&
                    a.Pet.OwnerId == userId);

            if (appointment == null)
                return NotFound(new
                {
                    message = "Appointment not found."
                });

            if (appointment.Status != "Pending" &&
                appointment.Status != "Confirmed")
            {
                return Conflict(new
                {
                    message =
                        "Only pending or confirmed appointments can be cancelled."
                });
            }

            appointment.Status = "Cancelled";

            await _context.SaveChangesAsync();

            return Ok(new
            {
                appointment.Id,
                appointment.Status,
                message = "Appointment cancelled successfully."
            });
        }
    }
}
