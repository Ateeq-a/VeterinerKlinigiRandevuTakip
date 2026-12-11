
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Controllers
{
    [Authorize]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AppointmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        private async Task LoadListsAsync(
            string userId,
            int? petId = null,
            int? veterinarianId = null,
            int? serviceId = null)
        {
            var pets = await _context.Pets
                .Where(p => p.OwnerId == userId)
                .OrderBy(p => p.Name)
                .ToListAsync();

            var veterinarians = await _context.Veterinarians
                .Where(v => v.IsActive || v.Id == veterinarianId)
                .OrderBy(v => v.FullName)
                .ToListAsync();

            var services = await _context.Services
                .Where(s => s.IsActive || s.Id == serviceId)
                .OrderBy(s => s.Name)
                .ToListAsync();

            ViewBag.PetId = new SelectList(
                pets, "Id", "Name", petId);

            ViewBag.VeterinarianId = new SelectList(
                veterinarians, "Id", "FullName", veterinarianId);

            ViewBag.ServiceId = new SelectList(
                services, "Id", "Name", serviceId);
        }

        private async Task ValidateBookingAsync(
            Appointment appointment,
            string userId,
            int? excludedAppointmentId = null)
        {
            ModelState.Remove(nameof(Appointment.DurationMinutes));
            ModelState.Remove(nameof(Appointment.Price));

            // 1. Check pet ownership.
            bool ownsPet = await _context.Pets.AnyAsync(p =>
                p.Id == appointment.PetId &&
                p.OwnerId == userId);

            if (!ownsPet)
            {
                ModelState.AddModelError(
                    nameof(Appointment.PetId),
                    "Please select one of your own pets.");
            }

            // 2. Check veterinarian.
            var veterinarian = await _context.Veterinarians
                .FirstOrDefaultAsync(v =>
                    v.Id == appointment.VeterinarianId &&
                    v.IsActive);

            if (veterinarian == null)
            {
                ModelState.AddModelError(
                    nameof(Appointment.VeterinarianId),
                    "Please select an active veterinarian.");
            }

            // 3. Check service.
            var service = await _context.Services
                .FirstOrDefaultAsync(s =>
                    s.Id == appointment.ServiceId &&
                    s.IsActive);

            if (service == null)
            {
                ModelState.AddModelError(
                    nameof(Appointment.ServiceId),
                    "Please select an active service.");
            }
            else
            {
                appointment.DurationMinutes = service.DurationMinutes;
                appointment.Price = service.Price;
            }

            // 4. Check appointment date.
            bool isFuture = appointment.AppointmentDate > DateTime.Now;

            if (!isFuture)
            {
                ModelState.AddModelError(
                    nameof(Appointment.AppointmentDate),
                    "Please select a future appointment date and time.");
            }

            if (veterinarian == null || service == null)
                return;

            // 5. Check clinic relationship.
            if (veterinarian.ClinicId != service.ClinicId)
            {
                ModelState.AddModelError(
                    nameof(Appointment.ServiceId),
                    "The service and veterinarian must belong to the same clinic.");

                return;
            }

            int clinicId = service.ClinicId;

            bool clinicIsActive = await _context.Clinics
                .AnyAsync(c =>
                    c.Id == clinicId &&
                    c.IsActive);

            if (!clinicIsActive)
            {
                ModelState.AddModelError(
                    nameof(Appointment.ServiceId),
                    "The selected clinic is not active.");

                return;
            }

            // 6. Check veterinarian-service assignment.
            bool canPerformService = await _context
                .VeterinarianServices
                .AnyAsync(vs =>
                    vs.VeterinarianId == veterinarian.Id &&
                    vs.ServiceId == service.Id);

            if (!canPerformService)
            {
                ModelState.AddModelError(
                    nameof(Appointment.ServiceId),
                    "The selected veterinarian does not provide this service.");
            }

            if (!isFuture || service.DurationMinutes <= 0)
                return;

            DateTime start = appointment.AppointmentDate;
            DateTime end = start.AddMinutes(service.DurationMinutes);

            TimeOnly startTime = TimeOnly.FromDateTime(start);
            TimeOnly endTime = TimeOnly.FromDateTime(end);

            // 7. Check clinic working hours.
            var workingHour = await _context.ClinicWorkingHours
                .AsNoTracking()
                .FirstOrDefaultAsync(h =>
                    h.ClinicId == clinicId &&
                    h.DayOfWeek == start.DayOfWeek);

            if (workingHour == null)
            {
                ModelState.AddModelError(
                    nameof(Appointment.AppointmentDate),
                    "No clinic working hours are configured for the selected day.");
            }
            else if (workingHour.IsClosed)
            {
                ModelState.AddModelError(
                    nameof(Appointment.AppointmentDate),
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
                    string opening = workingHour.OpeningTime
                        .ToString("HH:mm");

                    string closing = workingHour.ClosingTime
                        .ToString("HH:mm");

                    ModelState.AddModelError(
                        nameof(Appointment.AppointmentDate),
                        $"The appointment must start and finish within clinic working hours ({opening} - {closing}).");
                }
            }

            // 8. Check veterinarian availability.
            var availability = await _context
                .VeterinarianAvailabilities
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.VeterinarianId == veterinarian.Id &&
                    a.DayOfWeek == start.DayOfWeek);

            if (availability == null)
            {
                ModelState.AddModelError(
                    nameof(Appointment.AppointmentDate),
                    "No availability is configured for this veterinarian on the selected day.");
            }
            else if (!availability.IsAvailable)
            {
                ModelState.AddModelError(
                    nameof(Appointment.AppointmentDate),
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
                    string availableFrom = availability.StartTime
                        .ToString("HH:mm");

                    string availableUntil = availability.EndTime
                        .ToString("HH:mm");

                    ModelState.AddModelError(
                        nameof(Appointment.AppointmentDate),
                        $"The appointment must start and finish within veterinarian availability ({availableFrom} - {availableUntil}).");
                }
            }

            // 9. Check overlapping appointments.
            var existingAppointments = await _context.Appointments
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
                    nameof(Appointment.AppointmentDate),
                    "This veterinarian already has an appointment during the selected time.");
            }
        }

        // GET: Appointments
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            var appointments = await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Veterinarian)
                .Include(a => a.Service)
                .Where(a =>
                    a.Pet != null &&
                    a.Pet.OwnerId == userId)
                .OrderByDescending(a => a.AppointmentDate)
                .AsNoTracking()
                .ToListAsync();

            return View(appointments);
        }

        // GET: Appointments/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Veterinarian)
                .Include(a => a.Service)
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.Pet != null &&
                    a.Pet.OwnerId == userId);

            if (appointment == null)
                return NotFound();

            return View(appointment);
        }

        // GET: Appointments/Create
        public async Task<IActionResult> Create()
        {
            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            await LoadListsAsync(userId);

            return View();
        }

        // POST: Appointments/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("PetId,VeterinarianId,ServiceId,AppointmentDate")]
            Appointment appointment)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            appointment.Status = "Pending";

            await ValidateBookingAsync(appointment, userId);

            if (ModelState.IsValid)
            {
                _context.Appointments.Add(appointment);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadListsAsync(
                userId,
                appointment.PetId,
                appointment.VeterinarianId,
                appointment.ServiceId);

            return View(appointment);
        }

        // GET: Appointments/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.Pet != null &&
                    a.Pet.OwnerId == userId);

            if (appointment == null)
                return NotFound();

            if (appointment.Status == "Cancelled" ||
                appointment.Status == "Completed")
            {
                return BadRequest(
                    "This appointment can no longer be edited.");
            }

            await LoadListsAsync(
                userId,
                appointment.PetId,
                appointment.VeterinarianId,
                appointment.ServiceId);

            return View(appointment);
        }

        // POST: Appointments/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int? id,
            [Bind("Id,PetId,VeterinarianId,ServiceId,AppointmentDate")]
            Appointment appointment)
        {
            if (id == null || id != appointment.Id)
                return NotFound();

            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            var existingAppointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.Pet != null &&
                    a.Pet.OwnerId == userId);

            if (existingAppointment == null)
                return NotFound();

            if (existingAppointment.Status == "Cancelled" ||
                existingAppointment.Status == "Completed")
            {
                return BadRequest(
                    "This appointment can no longer be edited.");
            }

            await ValidateBookingAsync(
                appointment,
                userId,
                existingAppointment.Id);

            if (ModelState.IsValid)
            {
                existingAppointment.PetId = appointment.PetId;

                existingAppointment.VeterinarianId =
                    appointment.VeterinarianId;

                existingAppointment.ServiceId =
                    appointment.ServiceId;

                existingAppointment.AppointmentDate =
                    appointment.AppointmentDate;

                existingAppointment.DurationMinutes =
                    appointment.DurationMinutes;

                existingAppointment.Price = appointment.Price;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadListsAsync(
                userId,
                appointment.PetId,
                appointment.VeterinarianId,
                appointment.ServiceId);

            return View(appointment);
        }

        // GET: Appointments/Delete/5
        // Used to display the cancellation page.
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Veterinarian)
                .Include(a => a.Service)
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.Pet != null &&
                    a.Pet.OwnerId == userId);

            if (appointment == null)
                return NotFound();

            return View(appointment);
        }

        // POST: Appointments/Delete/5
        // Cancel without deleting the record.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.Pet != null &&
                    a.Pet.OwnerId == userId);

            if (appointment == null)
                return NotFound();

            if (appointment.Status != "Pending" &&
                appointment.Status != "Confirmed")
            {
                return BadRequest(
                    "Only pending or confirmed appointments can be cancelled.");
            }

            appointment.Status = "Cancelled";

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
