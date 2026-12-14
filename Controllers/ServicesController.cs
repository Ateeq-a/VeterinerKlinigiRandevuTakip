
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ServicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ServicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task LoadClinicsAsync(int? selectedClinicId = null)
        {
            var clinics = await _context.Clinics
                .Where(c => c.IsActive || c.Id == selectedClinicId)
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.ClinicId = new SelectList(
                clinics,
                "Id",
                "Name",
                selectedClinicId
            );
        }

        // GET: Services
        public async Task<IActionResult> Index()
        {
            var services = await _context.Services
                .Include(s => s.Clinic)
                .AsNoTracking()
                .ToListAsync();

            return View(services);
        }

        // GET: Services/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var service = await _context.Services
                .Include(s => s.Clinic)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null)
                return NotFound();

            return View(service);
        }

        // GET: Services/Create
        public async Task<IActionResult> Create()
        {
            await LoadClinicsAsync();
            return View();
        }

        // POST: Services/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Description,DurationMinutes,Price,ClinicId,IsActive")]
            Service service)
        {
            bool clinicExists = await _context.Clinics
                .AnyAsync(c => c.Id == service.ClinicId && c.IsActive);

            if (!clinicExists)
            {
                ModelState.AddModelError(
                    nameof(Service.ClinicId),
                    "Please select a valid active clinic."
                );
            }

            if (ModelState.IsValid)
            {
                _context.Services.Add(service);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadClinicsAsync(service.ClinicId);
            return View(service);
        }

        // GET: Services/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var service = await _context.Services.FindAsync(id);

            if (service == null)
                return NotFound();

            await LoadClinicsAsync(service.ClinicId);
            return View(service);
        }

        // POST: Services/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int? id,
            [Bind("Id,Name,Description,DurationMinutes,Price,ClinicId,IsActive")]
            Service service)
        {
            if (id == null || id != service.Id)
                return NotFound();

            var existingService = await _context.Services
                .FirstOrDefaultAsync(s => s.Id == id);

            if (existingService == null)
                return NotFound();

            bool clinicExists = await _context.Clinics
                .AnyAsync(c => c.Id == service.ClinicId &&
                    (c.IsActive || c.Id == existingService.ClinicId));

            if (!clinicExists)
            {
                ModelState.AddModelError(
                    nameof(Service.ClinicId),
                    "Please select a valid clinic."
                );
            }

            if (ModelState.IsValid)
            {
                existingService.Name = service.Name;
                existingService.Description = service.Description;
                existingService.DurationMinutes = service.DurationMinutes;
                existingService.Price = service.Price;
                existingService.ClinicId = service.ClinicId;
                existingService.IsActive = service.IsActive;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadClinicsAsync(service.ClinicId);
            return View(service);
        }

        // GET: Services/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var service = await _context.Services
                .Include(s => s.Clinic)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null)
                return NotFound();

            return View(service);
        }

        // POST: Services/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int? id)
        {
            if (id == null)
                return NotFound();

            var service = await _context.Services.FindAsync(id);

            if (service == null)
                return NotFound();

            bool isUsed =
                await _context.Appointments
                    .AnyAsync(a => a.ServiceId == id)
                ||
                await _context.VeterinarianServices
                    .AnyAsync(vs => vs.ServiceId == id);

            if (isUsed)
            {
                ModelState.AddModelError(
                    "",
                    "This service is in use. Deactivate it instead."
                );

                await _context.Entry(service)
                    .Reference(s => s.Clinic)
                    .LoadAsync();

                return View("Delete", service);
            }

            _context.Services.Remove(service);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
