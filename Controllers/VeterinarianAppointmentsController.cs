
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Controllers
{
    [Authorize(Roles = "Veterinarian")]
    public class VeterinarianAppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VeterinarianAppointmentsController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task<Veterinarian?> GetCurrentVeterinarianAsync()
        {
            var userId = User.FindFirst(
                ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId))
                return null;

            return await _context.Veterinarians
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.IdentityUserId == userId &&
                    v.IsActive);
        }

        // GET: VeterinarianAppointments
        public async Task<IActionResult> Index()
        {
            var veterinarian =
                await GetCurrentVeterinarianAsync();

            if (veterinarian == null)
                return Forbid();

            var appointments = await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Where(a =>
                    a.VeterinarianId == veterinarian.Id)
                .OrderByDescending(a => a.AppointmentDate)
                .AsNoTracking()
                .ToListAsync();

            return View(appointments);
        }

        // GET: VeterinarianAppointments/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var veterinarian =
                await GetCurrentVeterinarianAsync();

            if (veterinarian == null)
                return Forbid();

            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .AsNoTracking()
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.VeterinarianId == veterinarian.Id);

            if (appointment == null)
                return NotFound();

            return View(appointment);
        }

        // POST: VeterinarianAppointments/Confirm/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int id)
        {
            var veterinarian =
                await GetCurrentVeterinarianAsync();

            if (veterinarian == null)
                return Forbid();

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.VeterinarianId == veterinarian.Id);

            if (appointment == null)
                return NotFound();

            if (appointment.Status != "Pending")
                return BadRequest(
                    "Only pending appointments can be confirmed.");

            appointment.Status = "Confirmed";

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // POST: VeterinarianAppointments/Reject/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var veterinarian =
                await GetCurrentVeterinarianAsync();

            if (veterinarian == null)
                return Forbid();

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.VeterinarianId == veterinarian.Id);

            if (appointment == null)
                return NotFound();

            if (appointment.Status != "Pending")
                return BadRequest(
                    "Only pending appointments can be rejected.");

            appointment.Status = "Rejected";

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // POST: VeterinarianAppointments/Complete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(
            int id,
            string? examinationNote)
        {
            var veterinarian =
                await GetCurrentVeterinarianAsync();

            if (veterinarian == null)
                return Forbid();

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.VeterinarianId == veterinarian.Id);

            if (appointment == null)
                return NotFound();

            if (appointment.Status != "Confirmed")
                return BadRequest(
                    "Only confirmed appointments can be completed.");

            if (examinationNote != null &&
                examinationNote.Length > 2000)
            {
                ModelState.AddModelError(
                    "examinationNote",
                    "The examination note cannot exceed 2000 characters.");

                return BadRequest(ModelState);
            }

            appointment.ExaminationNote =
                string.IsNullOrWhiteSpace(examinationNote)
                    ? null
                    : examinationNote.Trim();

            appointment.Status = "Completed";

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(Details),
                new { id = appointment.Id });
        }
    }
}
