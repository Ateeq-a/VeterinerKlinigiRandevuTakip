
using Microsoft.AspNetCore.Mvc;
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

    // GET: VETERINARIANS
    public async Task<IActionResult> Index()    
    {
        return View(await _context.Veterinarians.ToListAsync());
    }

    // GET: VETERINARIANS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var veterinarian = await _context.Veterinarians
            .FirstOrDefaultAsync(m => m.Id == id);
        if (veterinarian == null)
        {
            return NotFound();
        }

        return View(veterinarian);
    }

    // GET: VETERINARIANS/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: VETERINARIANS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,FullName,Specialization,PhoneNumber,Email,ClinicId,Clinic,IsActive")] Veterinarian veterinarian)
    {
        if (ModelState.IsValid)
        {
            _context.Add(veterinarian);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(veterinarian);
    }

    // GET: VETERINARIANS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var veterinarian = await _context.Veterinarians.FindAsync(id);
        if (veterinarian == null)
        {
            return NotFound();
        }
        return View(veterinarian);
    }

    // POST: VETERINARIANS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("Id,FullName,Specialization,PhoneNumber,Email,ClinicId,Clinic,IsActive")] Veterinarian veterinarian)
    {
        if (id != veterinarian.Id)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(veterinarian);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!VeterinarianExists(veterinarian.Id))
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
        return View(veterinarian);
    }

    // GET: VETERINARIANS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var veterinarian = await _context.Veterinarians
            .FirstOrDefaultAsync(m => m.Id == id);
        if (veterinarian == null)
        {
            return NotFound();
        }

        return View(veterinarian);
    }

    // POST: VETERINARIANS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var veterinarian = await _context.Veterinarians.FindAsync(id);
        if (veterinarian != null)
        {
            _context.Veterinarians.Remove(veterinarian);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool VeterinarianExists(int? id)
    {
        return _context.Veterinarians.Any(e => e.Id == id);
    }
}
