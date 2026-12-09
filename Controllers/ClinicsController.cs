
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Models;
using VeterinerKlinigiRandevuTakip.Data;

public class ClinicsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ClinicsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: CLINICS
    public async Task<IActionResult> Index()    
    {
        return View(await _context.Clinics.ToListAsync());
    }

    // GET: CLINICS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var clinic = await _context.Clinics
            .FirstOrDefaultAsync(m => m.Id == id);
        if (clinic == null)
        {
            return NotFound();
        }

        return View(clinic);
    }

    // GET: CLINICS/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: CLINICS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Name,Address,PhoneNumber,Email,IsActive")] Clinic clinic)
    {
        if (ModelState.IsValid)
        {
            _context.Add(clinic);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(clinic);
    }

    // GET: CLINICS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var clinic = await _context.Clinics.FindAsync(id);
        if (clinic == null)
        {
            return NotFound();
        }
        return View(clinic);
    }

    // POST: CLINICS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,Name,Address,PhoneNumber,Email,IsActive")] Clinic clinic)
    {
        if (id != clinic.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(clinic);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ClinicExists(clinic.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(clinic);
    }

    // GET: CLINICS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var clinic = await _context.Clinics
            .FirstOrDefaultAsync(m => m.Id == id);
        if (clinic == null)
        {
            return NotFound();
        }

        return View(clinic);
    }

    // POST: CLINICS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var clinic = await _context.Clinics.FindAsync(id);
        if (clinic != null)
        {
            _context.Clinics.Remove(clinic);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool ClinicExists(int? id)
    {
        return _context.Clinics.Any(e => e.Id == id);
    }
}
