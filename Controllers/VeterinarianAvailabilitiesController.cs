
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinarianAvailabilitiesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VeterinarianAvailabilitiesController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task LoadListsAsync(
            int? selectedVeterinarianId = null)
        {
            var veterinarians = await _context.Veterinarians
                .Where(v => v.IsActive ||
                            v.Id == selectedVeterinarianId)
                .OrderBy(v => v.FullName)
                .ToListAsync();

            ViewBag.VeterinarianId = new SelectList(
                veterinarians,
                "Id",
                "FullName",
                selectedVeterinarianId);

            ViewBag.DaysOfWeek = Enum
                .GetValues<DayOfWeek>()
                .Select(day => new SelectListItem
                {
                    Value = ((int)day).ToString(),
                    Text = day.ToString()
                })
                .ToList();
        }

        private async Task ValidateAvailabilityAsync(
            VeterinarianAvailability availability,
            int? excludedId = null,
            int? originalVeterinarianId = null)
        {
            bool veterinarianExists =
                await _context.Veterinarians.AnyAsync(v =>
                    v.Id == availability.VeterinarianId &&
                    (v.IsActive ||
                     v.Id == originalVeterinarianId));

            if (!veterinarianExists)
            {
                ModelState.AddModelError(
                    nameof(VeterinarianAvailability.VeterinarianId),
                    "Please select a valid veterinarian.");
            }

            if (!Enum.IsDefined(availability.DayOfWeek))
            {
                ModelState.AddModelError(
                    nameof(VeterinarianAvailability.DayOfWeek),
                    "Please select a valid day.");
            }

            bool duplicate = await _context
                .VeterinarianAvailabilities
                .AnyAsync(a =>
                    a.VeterinarianId == availability.VeterinarianId &&
                    a.DayOfWeek == availability.DayOfWeek &&
                    a.Id != excludedId);

            if (duplicate)
            {
                ModelState.AddModelError(
                    nameof(VeterinarianAvailability.DayOfWeek),
                    "Availability for this day already exists for this veterinarian.");
            }

            if (!availability.IsAvailable)
            {
                ModelState.Remove(
                    nameof(VeterinarianAvailability.StartTime));

                ModelState.Remove(
                    nameof(VeterinarianAvailability.EndTime));

                availability.StartTime = TimeOnly.MinValue;
                availability.EndTime = TimeOnly.MinValue;
            }
            else if (availability.EndTime <= availability.StartTime)
            {
                ModelState.AddModelError(
                    nameof(VeterinarianAvailability.EndTime),
                    "End time must be later than start time.");
            }
        }

        // GET: VeterinarianAvailabilities
        public async Task<IActionResult> Index()
        {
            var availabilities = await _context
                .VeterinarianAvailabilities
                .Include(a => a.Veterinarian)
                .OrderBy(a => a.Veterinarian!.FullName)
                .ThenBy(a => a.DayOfWeek)
                .AsNoTracking()
                .ToListAsync();

            return View(availabilities);
        }

        // GET: VeterinarianAvailabilities/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var availability = await _context
                .VeterinarianAvailabilities
                .Include(a => a.Veterinarian)
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (availability == null)
                return NotFound();

            return View(availability);
        }

        // GET: VeterinarianAvailabilities/Create
        public async Task<IActionResult> Create()
        {
            await LoadListsAsync();

            return View(new VeterinarianAvailability
            {
                DayOfWeek = (DayOfWeek)(-1),
                IsAvailable = true
            });
        }

        // POST: VeterinarianAvailabilities/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("VeterinarianId,DayOfWeek,StartTime,EndTime,IsAvailable")]
            VeterinarianAvailability availability)
        {
            await ValidateAvailabilityAsync(availability);

            if (ModelState.IsValid)
            {
                _context.VeterinarianAvailabilities.Add(availability);

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadListsAsync(availability.VeterinarianId);

            return View(availability);
        }

        // GET: VeterinarianAvailabilities/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var availability = await _context
                .VeterinarianAvailabilities
                .FindAsync(id);

            if (availability == null)
                return NotFound();

            await LoadListsAsync(availability.VeterinarianId);

            return View(availability);
        }

        // POST: VeterinarianAvailabilities/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int? id,
            [Bind("Id,VeterinarianId,DayOfWeek,StartTime,EndTime,IsAvailable")]
            VeterinarianAvailability availability)
        {
            if (id == null || id != availability.Id)
                return NotFound();

            var existing = await _context
                .VeterinarianAvailabilities
                .FirstOrDefaultAsync(a => a.Id == id);

            if (existing == null)
                return NotFound();

            await ValidateAvailabilityAsync(
                availability,
                existing.Id,
                existing.VeterinarianId);

            if (ModelState.IsValid)
            {
                existing.VeterinarianId = availability.VeterinarianId;
                existing.DayOfWeek = availability.DayOfWeek;
                existing.StartTime = availability.StartTime;
                existing.EndTime = availability.EndTime;
                existing.IsAvailable = availability.IsAvailable;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadListsAsync(availability.VeterinarianId);

            return View(availability);
        }

        // GET: VeterinarianAvailabilities/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var availability = await _context
                .VeterinarianAvailabilities
                .Include(a => a.Veterinarian)
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (availability == null)
                return NotFound();

            return View(availability);
        }

        // POST: VeterinarianAvailabilities/Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int? id)
        {
            if (id == null)
                return NotFound();

            var availability = await _context
                .VeterinarianAvailabilities
                .FindAsync(id);

            if (availability == null)
                return NotFound();

            _context.VeterinarianAvailabilities.Remove(availability);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
