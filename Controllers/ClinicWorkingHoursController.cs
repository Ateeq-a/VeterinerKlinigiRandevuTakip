
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ClinicWorkingHoursController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ClinicWorkingHoursController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task LoadListsAsync(
            int? selectedClinicId = null)
        {
            var clinics = await _context.Clinics
                .Where(c => c.IsActive ||
                            c.Id == selectedClinicId)
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.ClinicId = new SelectList(
                clinics,
                "Id",
                "Name",
                selectedClinicId
            );

            ViewBag.DaysOfWeek = Enum
                .GetValues<DayOfWeek>()
                .Select(day => new SelectListItem
                {
                    Value = ((int)day).ToString(),
                    Text = day.ToString()
                })
                .ToList();
        }

        private async Task ValidateWorkingHourAsync(
            ClinicWorkingHour workingHour,
            int? excludedId = null,
            int? originalClinicId = null)
        {
            bool clinicExists = await _context.Clinics
                .AnyAsync(c =>
                    c.Id == workingHour.ClinicId &&
                    (c.IsActive || c.Id == originalClinicId));

            if (!clinicExists)
            {
                ModelState.AddModelError(
                    nameof(ClinicWorkingHour.ClinicId),
                    "Please select a valid clinic."
                );
            }

            if (!Enum.IsDefined(workingHour.DayOfWeek))
            {
                ModelState.AddModelError(
                    nameof(ClinicWorkingHour.DayOfWeek),
                    "Please select a valid day."
                );
            }

            bool dayAlreadyExists = await _context
                .ClinicWorkingHours
                .AnyAsync(h =>
                    h.ClinicId == workingHour.ClinicId &&
                    h.DayOfWeek == workingHour.DayOfWeek &&
                    h.Id != excludedId);

            if (dayAlreadyExists)
            {
                ModelState.AddModelError(
                    nameof(ClinicWorkingHour.DayOfWeek),
                    "Working hours for this day already exist for the selected clinic."
                );
            }

            if (workingHour.IsClosed)
            {
                ModelState.Remove(
                    nameof(ClinicWorkingHour.OpeningTime));

                ModelState.Remove(
                    nameof(ClinicWorkingHour.ClosingTime));

                workingHour.OpeningTime = TimeOnly.MinValue;
                workingHour.ClosingTime = TimeOnly.MinValue;
            }
            else
            {
                if (workingHour.ClosingTime <=
                    workingHour.OpeningTime)
                {
                    ModelState.AddModelError(
                        nameof(ClinicWorkingHour.ClosingTime),
                        "Closing time must be later than opening time."
                    );
                }
            }
        }

        // GET: ClinicWorkingHours
        public async Task<IActionResult> Index()
        {
            var workingHours = await _context
                .ClinicWorkingHours
                .Include(h => h.Clinic)
                .OrderBy(h => h.Clinic!.Name)
                .ThenBy(h => h.DayOfWeek)
                .AsNoTracking()
                .ToListAsync();

            return View(workingHours);
        }

        // GET: ClinicWorkingHours/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var workingHour = await _context
                .ClinicWorkingHours
                .Include(h => h.Clinic)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);

            if (workingHour == null)
                return NotFound();

            return View(workingHour);
        }

        // GET: ClinicWorkingHours/Create
        public async Task<IActionResult> Create()
        {
            await LoadListsAsync();

            return View();
        }

        // POST: ClinicWorkingHours/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("ClinicId,DayOfWeek,OpeningTime,ClosingTime,IsClosed")]
            ClinicWorkingHour workingHour)
        {
            await ValidateWorkingHourAsync(workingHour);

            if (ModelState.IsValid)
            {
                _context.ClinicWorkingHours.Add(workingHour);

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadListsAsync(workingHour.ClinicId);

            return View(workingHour);
        }

        // GET: ClinicWorkingHours/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var workingHour = await _context
                .ClinicWorkingHours
                .FindAsync(id);

            if (workingHour == null)
                return NotFound();

            await LoadListsAsync(workingHour.ClinicId);

            return View(workingHour);
        }

        // POST: ClinicWorkingHours/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int? id,
            [Bind("Id,ClinicId,DayOfWeek,OpeningTime,ClosingTime,IsClosed")]
            ClinicWorkingHour workingHour)
        {
            if (id == null || id != workingHour.Id)
                return NotFound();

            var existingWorkingHour = await _context
                .ClinicWorkingHours
                .FirstOrDefaultAsync(h => h.Id == id);

            if (existingWorkingHour == null)
                return NotFound();

            await ValidateWorkingHourAsync(
                workingHour,
                existingWorkingHour.Id,
                existingWorkingHour.ClinicId
            );

            if (ModelState.IsValid)
            {
                existingWorkingHour.ClinicId =
                    workingHour.ClinicId;

                existingWorkingHour.DayOfWeek =
                    workingHour.DayOfWeek;

                existingWorkingHour.OpeningTime =
                    workingHour.OpeningTime;

                existingWorkingHour.ClosingTime =
                    workingHour.ClosingTime;

                existingWorkingHour.IsClosed =
                    workingHour.IsClosed;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            await LoadListsAsync(workingHour.ClinicId);

            return View(workingHour);
        }

        // GET: ClinicWorkingHours/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var workingHour = await _context
                .ClinicWorkingHours
                .Include(h => h.Clinic)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id);

            if (workingHour == null)
                return NotFound();

            return View(workingHour);
        }

        // POST: ClinicWorkingHours/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int? id)
        {
            if (id == null)
                return NotFound();

            var workingHour = await _context
                .ClinicWorkingHours
                .FindAsync(id);

            if (workingHour == null)
                return NotFound();

            _context.ClinicWorkingHours.Remove(workingHour);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
