
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.ClinicCount =
                await _context.Clinics.CountAsync();

            ViewBag.VeterinarianCount =
                await _context.Veterinarians.CountAsync();

            ViewBag.ServiceCount =
                await _context.Services.CountAsync();

            ViewBag.PetCount =
                await _context.Pets.CountAsync();

            ViewBag.AppointmentCount =
                await _context.Appointments.CountAsync();

            ViewBag.PendingCount =
                await _context.Appointments
                    .CountAsync(a => a.Status == "Pending");

            var recentAppointments = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Pet)
                .Include(a => a.Veterinarian)
                .Include(a => a.Service)
                .OrderByDescending(a => a.AppointmentDate)
                .Take(5)
                .ToListAsync();

            return View(recentAppointments);
        }
    }
}
