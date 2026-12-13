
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
    public class VaccineRecordsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VaccineRecordsController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        private async Task LoadPetsAsync(
            string userId,
            int? selectedPetId = null)
        {
            var pets = await _context.Pets
                .Where(p => p.OwnerId == userId)
                .OrderBy(p => p.Name)
                .ToListAsync();

            ViewBag.PetId = new SelectList(
                pets,
                "Id",
                "Name",
                selectedPetId);
        }

        private async Task ValidateRecordAsync(
            VaccineRecord record,
            string userId)
        {
            // A user can only select their own pet.
            bool ownsPet = await _context.Pets
                .AnyAsync(p =>
                    p.Id == record.PetId &&
                    p.OwnerId == userId);

            if (!ownsPet)
            {
                ModelState.AddModelError(
                    nameof(VaccineRecord.PetId),
                    "Please select one of your own pets.");
            }

            // Vaccination must have a valid administration date.
            if (record.DateAdministered == default)
            {
                ModelState.AddModelError(
                    nameof(VaccineRecord.DateAdministered),
                    "Please select the vaccination date.");
            }
            else if (record.DateAdministered.Date > DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(VaccineRecord.DateAdministered),
                    "The vaccination date cannot be in the future.");
            }

            // Next dose must follow the administration date.
            if (record.NextDoseDate == default)
            {
                ModelState.AddModelError(
                    nameof(VaccineRecord.NextDoseDate),
                    "Please select the next dose date.");
            }
            else if (record.DateAdministered != default &&
                     record.NextDoseDate.Date <=
                     record.DateAdministered.Date)
            {
                ModelState.AddModelError(
                    nameof(VaccineRecord.NextDoseDate),
                    "The next dose date must be after the vaccination date.");
            }
        }

        // GET: VaccineRecords
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            var records = await _context.VaccineRecords
                .Include(r => r.Pet)
                .Where(r =>
                    r.Pet != null &&
                    r.Pet.OwnerId == userId)
                .OrderBy(r => r.NextDoseDate)
                .AsNoTracking()
                .ToListAsync();

            return View(records);
        }

        // GET: VaccineRecords/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            var record = await _context.VaccineRecords
                .Include(r => r.Pet)
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.Pet != null &&
                    r.Pet.OwnerId == userId);

            if (record == null)
                return NotFound();

            return View(record);
        }

        // GET: VaccineRecords/Create
        public async Task<IActionResult> Create()
        {
            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            await LoadPetsAsync(userId);

            return View(new VaccineRecord
            {
                DateAdministered = DateTime.Today
            });
        }

        // POST: VaccineRecords/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("PetId,VaccineName,DateAdministered,NextDoseDate")]
            VaccineRecord record)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            await ValidateRecordAsync(record, userId);

            if (ModelState.IsValid)
            {
                _context.VaccineRecords.Add(record);

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadPetsAsync(userId, record.PetId);

            return View(record);
        }

        // GET: VaccineRecords/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            var record = await _context.VaccineRecords
                .Include(r => r.Pet)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.Pet != null &&
                    r.Pet.OwnerId == userId);

            if (record == null)
                return NotFound();

            await LoadPetsAsync(userId, record.PetId);

            return View(record);
        }

        // POST: VaccineRecords/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int? id,
            [Bind("Id,PetId,VaccineName,DateAdministered,NextDoseDate")]
            VaccineRecord record)
        {
            if (id == null || id != record.Id)
                return NotFound();

            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            // Only the owner of the existing record can edit it.
            var existingRecord = await _context.VaccineRecords
                .Include(r => r.Pet)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.Pet != null &&
                    r.Pet.OwnerId == userId);

            if (existingRecord == null)
                return NotFound();

            // Also validate the new PetId if it was changed.
            await ValidateRecordAsync(record, userId);

            if (ModelState.IsValid)
            {
                existingRecord.PetId = record.PetId;
                existingRecord.VaccineName = record.VaccineName;
                existingRecord.DateAdministered =
                    record.DateAdministered;
                existingRecord.NextDoseDate =
                    record.NextDoseDate;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadPetsAsync(userId, record.PetId);

            return View(record);
        }

        // GET: VaccineRecords/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            var record = await _context.VaccineRecords
                .Include(r => r.Pet)
                .AsNoTracking()
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.Pet != null &&
                    r.Pet.OwnerId == userId);

            if (record == null)
                return NotFound();

            return View(record);
        }

        // POST: VaccineRecords/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int? id)
        {
            if (id == null)
                return NotFound();

            var userId = GetCurrentUserId();

            if (userId == null)
                return Challenge();

            var record = await _context.VaccineRecords
                .Include(r => r.Pet)
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.Pet != null &&
                    r.Pet.OwnerId == userId);

            if (record == null)
                return NotFound();

            _context.VaccineRecords.Remove(record);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
