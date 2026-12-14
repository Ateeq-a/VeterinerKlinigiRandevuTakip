
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinarianServicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VeterinarianServicesController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task LoadListsAsync(
            int? veterinarianId = null,
            int? serviceId = null)
        {
            var veterinarians = await _context.Veterinarians
                .Where(v => v.IsActive || v.Id == veterinarianId)
                .OrderBy(v => v.FullName)
                .ToListAsync();

            var services = await _context.Services
                .Where(s => s.IsActive || s.Id == serviceId)
                .OrderBy(s => s.Name)
                .ToListAsync();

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

        private async Task ValidateLinkAsync(
            VeterinarianService link,
            int? excludedId = null)
        {
            var veterinarian = await _context.Veterinarians
                .FirstOrDefaultAsync(v =>
                    v.Id == link.VeterinarianId &&
                    v.IsActive);

            var service = await _context.Services
                .FirstOrDefaultAsync(s =>
                    s.Id == link.ServiceId &&
                    s.IsActive);

            if (veterinarian == null)
            {
                ModelState.AddModelError(
                    nameof(VeterinarianService.VeterinarianId),
                    "Please select an active veterinarian.");
            }

            if (service == null)
            {
                ModelState.AddModelError(
                    nameof(VeterinarianService.ServiceId),
                    "Please select an active service.");
            }

            if (veterinarian != null && service != null)
            {
                if (veterinarian.ClinicId != service.ClinicId)
                {
                    ModelState.AddModelError(
                        nameof(VeterinarianService.ServiceId),
                        "The veterinarian and service must belong to the same clinic.");
                }

                bool clinicIsActive = await _context.Clinics
                    .AnyAsync(c =>
                        c.Id == service.ClinicId &&
                        c.IsActive);

                if (!clinicIsActive)
                {
                    ModelState.AddModelError(
                        nameof(VeterinarianService.ServiceId),
                        "The clinic is not active.");
                }
            }

            bool duplicate = await _context.VeterinarianServices
                .AnyAsync(vs =>
                    vs.VeterinarianId == link.VeterinarianId &&
                    vs.ServiceId == link.ServiceId &&
                    vs.Id != excludedId);

            if (duplicate)
            {
                ModelState.AddModelError(
                    nameof(VeterinarianService.ServiceId),
                    "This service is already assigned to this veterinarian.");
            }
        }

        // GET: VeterinarianServices
        public async Task<IActionResult> Index()
        {
            var links = await _context.VeterinarianServices
                .Include(vs => vs.Veterinarian)
                .Include(vs => vs.Service)
                .OrderBy(vs => vs.Veterinarian!.FullName)
                .ThenBy(vs => vs.Service!.Name)
                .AsNoTracking()
                .ToListAsync();

            return View(links);
        }

        // GET: VeterinarianServices/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var link = await _context.VeterinarianServices
                .Include(vs => vs.Veterinarian)
                .Include(vs => vs.Service)
                .AsNoTracking()
                .FirstOrDefaultAsync(vs => vs.Id == id);

            if (link == null)
                return NotFound();

            return View(link);
        }

        // GET: VeterinarianServices/Create
        public async Task<IActionResult> Create()
        {
            await LoadListsAsync();

            return View();
        }

        // POST: VeterinarianServices/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("VeterinarianId,ServiceId")]
            VeterinarianService link)
        {
            await ValidateLinkAsync(link);

            if (ModelState.IsValid)
            {
                _context.VeterinarianServices.Add(link);

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadListsAsync(
                link.VeterinarianId,
                link.ServiceId);

            return View(link);
        }

        // GET: VeterinarianServices/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var link = await _context.VeterinarianServices
                .FindAsync(id);

            if (link == null)
                return NotFound();

            await LoadListsAsync(
                link.VeterinarianId,
                link.ServiceId);

            return View(link);
        }

        // POST: VeterinarianServices/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int? id,
            [Bind("Id,VeterinarianId,ServiceId")]
            VeterinarianService link)
        {
            if (id == null || id != link.Id)
                return NotFound();

            var existing = await _context.VeterinarianServices
                .FirstOrDefaultAsync(vs => vs.Id == id);

            if (existing == null)
                return NotFound();

            await ValidateLinkAsync(link, existing.Id);

            if (ModelState.IsValid)
            {
                existing.VeterinarianId = link.VeterinarianId;
                existing.ServiceId = link.ServiceId;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadListsAsync(
                link.VeterinarianId,
                link.ServiceId);

            return View(link);
        }

        // GET: VeterinarianServices/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var link = await _context.VeterinarianServices
                .Include(vs => vs.Veterinarian)
                .Include(vs => vs.Service)
                .AsNoTracking()
                .FirstOrDefaultAsync(vs => vs.Id == id);

            if (link == null)
                return NotFound();

            return View(link);
        }

        // POST: VeterinarianServices/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int? id)
        {
            if (id == null)
                return NotFound();

            var link = await _context.VeterinarianServices
                .FindAsync(id);

            if (link == null)
                return NotFound();

            _context.VeterinarianServices.Remove(link);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
