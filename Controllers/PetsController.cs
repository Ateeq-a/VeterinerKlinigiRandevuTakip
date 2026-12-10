
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Models;
using VeterinerKlinigiRandevuTakip.Data;

[Authorize]
public class PetsController : Controller
{
    private readonly ApplicationDbContext _context;

    public PetsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Get current logged-in user ID
    private string? GetCurrentUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
    }

    // GET: PETS
    public async Task<IActionResult> Index()
    {
        var ownerId = GetCurrentUserId();

        if (ownerId == null)
            return Challenge();

        var pets = await _context.Pets
            .Where(p => p.OwnerId == ownerId)
            .ToListAsync();

        return View(pets);
    }

    // GET: PETS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
            return NotFound();

        var ownerId = GetCurrentUserId();

        var pet = await _context.Pets
            .FirstOrDefaultAsync(p =>
                p.Id == id && p.OwnerId == ownerId);

        if (pet == null)
            return NotFound();

        return View(pet);
    }

    // GET: PETS/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: PETS/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("Name,Species,Breed,BirthDate,WeightKg,PhotoPath")]
        Pet pet)
    {
        var ownerId = GetCurrentUserId();

        if (ownerId == null)
            return Challenge();

        // Assign current user as pet owner
        pet.OwnerId = ownerId;

        // Remove validation error for OwnerId
        ModelState.Remove(nameof(Pet.OwnerId));

        if (ModelState.IsValid)
        {
            _context.Pets.Add(pet);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        return View(pet);
    }

    // GET: PETS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
            return NotFound();

        var ownerId = GetCurrentUserId();

        var pet = await _context.Pets
            .FirstOrDefaultAsync(p =>
                p.Id == id && p.OwnerId == ownerId);

        if (pet == null)
            return NotFound();

        return View(pet);
    }

    // POST: PETS/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int? id,
        [Bind("Id,Name,Species,Breed,BirthDate,WeightKg,PhotoPath")]
        Pet pet)
    {
        if (id == null || id != pet.Id)
            return NotFound();

        var ownerId = GetCurrentUserId();

        if (ownerId == null)
            return Challenge();

        // Keep the original owner
        pet.OwnerId = ownerId;

        // Remove validation error for OwnerId
        ModelState.Remove(nameof(Pet.OwnerId));

        // Find pet belonging to current user
        var existingPet = await _context.Pets
            .FirstOrDefaultAsync(p =>
                p.Id == id && p.OwnerId == ownerId);

        if (existingPet == null)
            return NotFound();

        if (ModelState.IsValid)
        {
            existingPet.Name = pet.Name;
            existingPet.Species = pet.Species;
            existingPet.Breed = pet.Breed;
            existingPet.BirthDate = pet.BirthDate;
            existingPet.WeightKg = pet.WeightKg;
            existingPet.PhotoPath = pet.PhotoPath;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        return View(pet);
    }

    // GET: PETS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
            return NotFound();

        var ownerId = GetCurrentUserId();

        var pet = await _context.Pets
            .FirstOrDefaultAsync(p =>
                p.Id == id && p.OwnerId == ownerId);

        if (pet == null)
            return NotFound();

        return View(pet);
    }

    // POST: PETS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        if (id == null)
            return NotFound();

        var ownerId = GetCurrentUserId();

        var pet = await _context.Pets
            .FirstOrDefaultAsync(p =>
                p.Id == id && p.OwnerId == ownerId);

        if (pet == null)
            return NotFound();

        _context.Pets.Remove(pet);

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }
}
