
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Models;
using VeterinerKlinigiRandevuTakip.Data;

public class VeterinariansController : Controller
{
    private readonly ApplicationDbContext _context;

    public VeterinariansController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Load clinics for dropdown lists
    private async Task LoadClinicsAsync(int? selectedClinicId = null)
    {
        var clinics = await _context.Clinics
            .OrderBy(c => c.Name)
            .ToListAsync();

        ViewData["ClinicId"] = new SelectList(
            clinics,
            "Id",
            "Name",
            selectedClinicId
        );
    }

    // GET: Veterinarians
    public async Task<IActionResult> Index()
    {
        var veterinarians = await _context.Veterinarians
            .Include(v => v.Clinic)
            .ToListAsync();

        return View(veterinarians);
    }

    // GET: Veterinarians/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var veterinarian = await _context.Veterinarians
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (veterinarian == null)
            return NotFound();

        return View(veterinarian);
    }

    // GET: Veterinarians/Create
    public async Task<IActionResult> Create()
    {
        await LoadClinicsAsync();
        return View();
    }

    // POST: Veterinarians/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Id,FullName,Specialization,PhoneNumber,Email,ClinicId,IsActive")]
        Veterinarian veterinarian)
    {
        if (ModelState.IsValid &&
            await _context.Clinics.AnyAsync(c => c.Id == veterinarian.ClinicId))
        {
            _context.Add(veterinarian);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        if (ModelState.IsValid)
            ModelState.AddModelError("ClinicId", "Please select a valid clinic.");

        await LoadClinicsAsync(veterinarian.ClinicId);
        return View(veterinarian);
    }

    // GET: Veterinarians/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var veterinarian = await _context.Veterinarians.FindAsync(id);

        if (veterinarian == null)
            return NotFound();

        await LoadClinicsAsync(veterinarian.ClinicId);

        return View(veterinarian);
    }

    // POST: Veterinarians/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int? id,
        [Bind("Id,FullName,Specialization,PhoneNumber,Email,ClinicId,IsActive")]
        Veterinarian veterinarian)
    {
        if (id == null || id != veterinarian.Id)
            return NotFound();

        if (!ModelState.IsValid)
        {
            await LoadClinicsAsync(veterinarian.ClinicId);
            return View(veterinarian);
        }

        var clinicExists = await _context.Clinics
            .AnyAsync(c => c.Id == veterinarian.ClinicId);

        if (!clinicExists)
        {
            ModelState.AddModelError("ClinicId", "Please select a valid clinic.");
            await LoadClinicsAsync(veterinarian.ClinicId);
            return View(veterinarian);
        }

        var existingVeterinarian = await _context.Veterinarians.FindAsync(id);

        if (existingVeterinarian == null)
            return NotFound();

        existingVeterinarian.FullName = veterinarian.FullName;
        existingVeterinarian.Specialization = veterinarian.Specialization;
        existingVeterinarian.PhoneNumber = veterinarian.PhoneNumber;
        existingVeterinarian.Email = veterinarian.Email;
        existingVeterinarian.ClinicId = veterinarian.ClinicId;
        existingVeterinarian.IsActive = veterinarian.IsActive;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!VeterinarianExists(veterinarian.Id))
                return NotFound();

            throw;
        }

        return RedirectToAction(nameof(Index));
    }

    // GET: Veterinarians/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var veterinarian = await _context.Veterinarians
            .Include(v => v.Clinic)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (veterinarian == null)
            return NotFound();

        return View(veterinarian);
    }

    // POST: Veterinarians/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var veterinarian = await _context.Veterinarians.FindAsync(id);

        if (veterinarian != null)
        {
            _context.Veterinarians.Remove(veterinarian);
            await _context.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Index));
    }

    private bool VeterinarianExists(int id)
    {
        return _context.Veterinarians.Any(e => e.Id == id);
    }
}
