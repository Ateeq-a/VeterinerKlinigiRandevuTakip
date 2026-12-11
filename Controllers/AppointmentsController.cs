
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
            // These values are calculated by the server.
            ModelState.Remove(nameof(Appointment.DurationMinutes));
            ModelState.Remove(nameof(Appointment.Price));

            bool ownsPet = await _context.Pets
                .AnyAsync(p =>
                    p.Id == appointment.PetId &&
                    p.OwnerId == userId);

            if (!ownsPet)
            {
                ModelState.AddModelError(
                    nameof(Appointment.PetId),
                    "Please select one of your own pets.");
            }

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
                appointment.DurationMinutes =
                    service.DurationMinutes;

                appointment.Price = service.Price;
            }

            if (veterinarian != null && service != null)
            {
                if (veterinarian.ClinicId != service.ClinicId)
                {
                    ModelState.AddModelError(
                        nameof(Appointment.ServiceId),
                        "The service and veterinarian must belong to the same clinic.");
                }

                bool clinicIsActive = await _context.Clinics
                    .AnyAsync(c =>
                        c.Id == service.ClinicId &&
                        c.IsActive);

                if (!clinicIsActive)
                {
                    ModelState.AddModelError(
                        nameof(Appointment.ServiceId),
                        "The selected clinic is not active.");
                }
            }

            if (appointment.AppointmentDate <= DateTime.Now)
            {
                ModelState.AddModelError(
                    nameof(Appointment.AppointmentDate),
                    "Please select a future appointment date and time.");
            }

            if (veterinarian != null &&
                service != null &&
                appointment.AppointmentDate > DateTime.Now &&
                service.DurationMinutes > 0)
            {
                DateTime start = appointment.AppointmentDate;

                DateTime end = start.AddMinutes(
                    service.DurationMinutes);

                // Read nearby appointments, then compare time ranges.
                var existingAppointments = await _context.Appointments
                    .Where(a =>
                        a.VeterinarianId == veterinarian.Id &&
                        a.Id != excludedAppointmentId &&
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
                .Where(a => a.Pet != null &&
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
                appointment, userId, existingAppointment.Id);

            if (ModelState.IsValid)
            {
                existingAppointment.PetId = appointment.PetId;
                existingAppointment.VeterinarianId =
                    appointment.VeterinarianId;
                existingAppointment.ServiceId = appointment.ServiceId;
                existingAppointment.AppointmentDate =
                    appointment.AppointmentDate;
                existingAppointment.DurationMinutes =
                    appointment.DurationMinutes;
                existingAppointment.Price = appointment.Price;

                // Status and ExaminationNote are not user-editable.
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

            _context.Appointments.Remove(appointment);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
