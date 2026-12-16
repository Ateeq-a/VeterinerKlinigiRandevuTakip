
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Models;
using VeterinerKlinigiRandevuTakip.Services;

namespace VeterinerKlinigiRandevuTakip.Controllers
{
    [Authorize]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IVeterinaryClinicService _clinicService;

        public AppointmentsController(
            ApplicationDbContext context,
            IVeterinaryClinicService clinicService)
        {
            _context = context;
            _clinicService = clinicService;
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirstValue(
                ClaimTypes.NameIdentifier);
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
                pets,
                "Id",
                "Name",
                petId);

            ViewBag.VeterinarianId = new SelectList(
                veterinarians,
                "Id",
                "FullName",
                veterinarianId);

            ViewBag.ServiceId = new SelectList(
                services,
                "Id",
                "Name",
                serviceId);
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

            ModelState.Remove(nameof(Appointment.DurationMinutes));
            ModelState.Remove(nameof(Appointment.Price));

            if (!ModelState.IsValid)
            {
                await LoadListsAsync(
                    userId,
                    appointment.PetId,
                    appointment.VeterinarianId,
                    appointment.ServiceId);

                return View(appointment);
            }

            var result = await _clinicService.CreateAppointmentAsync(
                userId,
                appointment.PetId,
                appointment.VeterinarianId,
                appointment.ServiceId,
                appointment.AppointmentDate);

            if (!result.Success)
            {
                ModelState.AddModelError(
                    string.Empty,
                    result.Message);

                await LoadListsAsync(
                    userId,
                    appointment.PetId,
                    appointment.VeterinarianId,
                    appointment.ServiceId);

                return View(appointment);
            }

            return RedirectToAction(nameof(Index));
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

            if (appointment.Status != "Pending" &&
                appointment.Status != "Confirmed")
            {
                return BadRequest(
                    "Only pending or confirmed appointments can be edited.");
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

            ModelState.Remove(nameof(Appointment.DurationMinutes));
            ModelState.Remove(nameof(Appointment.Price));

            if (!ModelState.IsValid)
            {
                await LoadListsAsync(
                    userId,
                    appointment.PetId,
                    appointment.VeterinarianId,
                    appointment.ServiceId);

                return View(appointment);
            }

            var result = await _clinicService.UpdateAppointmentAsync(
                userId,
                appointment.Id,
                appointment.PetId,
                appointment.VeterinarianId,
                appointment.ServiceId,
                appointment.AppointmentDate);

            if (!result.Success)
            {
                ModelState.AddModelError(
                    string.Empty,
                    result.Message);

                await LoadListsAsync(
                    userId,
                    appointment.PetId,
                    appointment.VeterinarianId,
                    appointment.ServiceId);

                return View(appointment);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: Appointments/Delete/5
        // Displays the cancellation confirmation page.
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
        // Cancels the appointment without deleting its record.
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int? id)
        {
            if (id == null)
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

            var result = await _clinicService.CancelAppointmentAsync(
                userId,
                id.Value);

            if (!result.Success)
                return BadRequest(result.Message);

            return RedirectToAction(nameof(Index));
        }
    }
}
