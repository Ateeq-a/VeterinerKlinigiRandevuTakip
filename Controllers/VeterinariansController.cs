
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinariansController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinariansController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private async Task LoadClinicsAsync(
            int? selectedClinicId = null)
        {
            var clinics = await _context.Clinics
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewData["ClinicId"] = new SelectList(
                clinics,
                "Id",
                "Name",
                selectedClinicId);
        }

        private async Task LoadIdentityUsersAsync(
            int veterinarianId,
            string? selectedUserId = null)
        {
            var linkedUserIds = await _context.Veterinarians
                .Where(v =>
                    v.Id != veterinarianId &&
                    v.IdentityUserId != null)
                .Select(v => v.IdentityUserId!)
                .ToListAsync();

            var adminUsers = await _userManager
                .GetUsersInRoleAsync("Admin");

            var excludedIds = linkedUserIds
                .Concat(adminUsers.Select(u => u.Id))
                .ToHashSet();

            var users = await _userManager.Users
                .AsNoTracking()
                .OrderBy(u => u.Email)
                .ToListAsync();

            var availableUsers = users
                .Where(u => !excludedIds.Contains(u.Id))
                .Select(u => new SelectListItem
                {
                    Value = u.Id,
                    Text = u.Email ?? u.UserName ?? u.Id
                })
                .ToList();

            ViewBag.IdentityUsers = new SelectList(
                availableUsers,
                "Value",
                "Text",
                selectedUserId);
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
                .FirstOrDefaultAsync(v => v.Id == id);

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
                await _context.Clinics.AnyAsync(
                    c => c.Id == veterinarian.ClinicId))
            {
                _context.Add(veterinarian);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            if (ModelState.IsValid)
            {
                ModelState.AddModelError(
                    "ClinicId",
                    "Please select a valid clinic.");
            }

            await LoadClinicsAsync(veterinarian.ClinicId);
            return View(veterinarian);
        }

        // GET: Veterinarians/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var veterinarian = await _context.Veterinarians
                .FindAsync(id);

            if (veterinarian == null)
                return NotFound();

            await LoadClinicsAsync(veterinarian.ClinicId);

            await LoadIdentityUsersAsync(
                veterinarian.Id,
                veterinarian.IdentityUserId);

            return View(veterinarian);
        }

        // POST: Veterinarians/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int? id,
            [Bind("Id,FullName,Specialization,PhoneNumber,Email,ClinicId,IsActive,IdentityUserId")]
            Veterinarian veterinarian)
        {
            if (id == null || id != veterinarian.Id)
                return NotFound();

            var existingVeterinarian =
                await _context.Veterinarians.FindAsync(id);

            if (existingVeterinarian == null)
                return NotFound();

            var clinicExists = await _context.Clinics
                .AnyAsync(c => c.Id == veterinarian.ClinicId);

            if (!clinicExists)
            {
                ModelState.AddModelError(
                    nameof(Veterinarian.ClinicId),
                    "Please select a valid clinic.");
            }

            var newUserId = string.IsNullOrWhiteSpace(
                veterinarian.IdentityUserId)
                    ? null
                    : veterinarian.IdentityUserId.Trim();

            ApplicationUser? selectedUser = null;

            if (newUserId != null)
            {
                selectedUser = await _userManager
                    .FindByIdAsync(newUserId);

                if (selectedUser == null)
                {
                    ModelState.AddModelError(
                        nameof(Veterinarian.IdentityUserId),
                        "The selected user account does not exist.");
                }
                else
                {
                    if (await _userManager.IsInRoleAsync(
                        selectedUser, "Admin"))
                    {
                        ModelState.AddModelError(
                            nameof(Veterinarian.IdentityUserId),
                            "An Admin account cannot be linked to a veterinarian.");
                    }

                    bool alreadyLinked =
                        await _context.Veterinarians.AnyAsync(v =>
                            v.Id != veterinarian.Id &&
                            v.IdentityUserId == newUserId);

                    if (alreadyLinked)
                    {
                        ModelState.AddModelError(
                            nameof(Veterinarian.IdentityUserId),
                            "This account is already linked to another veterinarian.");
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                await LoadClinicsAsync(veterinarian.ClinicId);
                await LoadIdentityUsersAsync(
                    veterinarian.Id,
                    newUserId);

                return View(veterinarian);
            }

            string? previousUserId =
                existingVeterinarian.IdentityUserId;

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Grant Veterinarian role to the selected account.
                if (selectedUser != null &&
                    !await _userManager.IsInRoleAsync(
                        selectedUser, "Veterinarian"))
                {
                    var addRoleResult =
                        await _userManager.AddToRoleAsync(
                            selectedUser, "Veterinarian");

                    if (!addRoleResult.Succeeded)
                    {
                        ModelState.AddModelError(
                            nameof(Veterinarian.IdentityUserId),
                            "Could not assign the Veterinarian role.");

                        await LoadClinicsAsync(veterinarian.ClinicId);
                        await LoadIdentityUsersAsync(
                            veterinarian.Id, newUserId);

                        return View(veterinarian);
                    }

                    var stampResult =
                        await _userManager.UpdateSecurityStampAsync(
                            selectedUser);

                    if (!stampResult.Succeeded)
                    {
                        ModelState.AddModelError(
                            nameof(Veterinarian.IdentityUserId),
                            "Could not update account security.");

                        await LoadClinicsAsync(veterinarian.ClinicId);
                        await LoadIdentityUsersAsync(
                            veterinarian.Id, newUserId);

                        return View(veterinarian);
                    }
                }

                existingVeterinarian.FullName =
                    veterinarian.FullName;

                existingVeterinarian.Specialization =
                    veterinarian.Specialization;

                existingVeterinarian.PhoneNumber =
                    veterinarian.PhoneNumber;

                existingVeterinarian.Email =
                    veterinarian.Email;

                existingVeterinarian.ClinicId =
                    veterinarian.ClinicId;

                existingVeterinarian.IsActive =
                    veterinarian.IsActive;

                existingVeterinarian.IdentityUserId =
                    newUserId;

                await _context.SaveChangesAsync();

                // Revoke the old account's Veterinarian role
                // when it is unlinked or replaced.
                if (previousUserId != null &&
                    previousUserId != newUserId)
                {
                    var previousUser = await _userManager
                        .FindByIdAsync(previousUserId);

                    if (previousUser != null &&
                        await _userManager.IsInRoleAsync(
                            previousUser, "Veterinarian"))
                    {
                        var removeRoleResult =
                            await _userManager.RemoveFromRoleAsync(
                                previousUser, "Veterinarian");

                        if (!removeRoleResult.Succeeded)
                        {
                            ModelState.AddModelError(
                                nameof(Veterinarian.IdentityUserId),
                                "Could not remove the previous account's role.");

                            await LoadClinicsAsync(veterinarian.ClinicId);
                            await LoadIdentityUsersAsync(
                                veterinarian.Id, newUserId);

                            return View(veterinarian);
                        }

                        var stampResult =
                            await _userManager.UpdateSecurityStampAsync(
                                previousUser);

                        if (!stampResult.Succeeded)
                        {
                            ModelState.AddModelError(
                                nameof(Veterinarian.IdentityUserId),
                                "Could not update the previous account's security.");

                            await LoadClinicsAsync(veterinarian.ClinicId);
                            await LoadIdentityUsersAsync(
                                veterinarian.Id, newUserId);

                            return View(veterinarian);
                        }
                    }
                }

                await transaction.CommitAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!VeterinarianExists(veterinarian.Id))
                    return NotFound();

                throw;
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(
                    nameof(Veterinarian.IdentityUserId),
                    "Could not save the account link. Please check whether it is already assigned.");

                await LoadClinicsAsync(veterinarian.ClinicId);
                await LoadIdentityUsersAsync(
                    veterinarian.Id, newUserId);

                return View(veterinarian);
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
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veterinarian == null)
                return NotFound();

            return View(veterinarian);
        }

        // POST: Veterinarians/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int? id)
        {
            if (id == null)
                return NotFound();

            var veterinarian = await _context.Veterinarians
                .FindAsync(id);

            if (veterinarian != null)
            {
                if (veterinarian.IdentityUserId != null)
                {
                    return BadRequest(
                        "Unlink the login account in Edit before deleting this veterinarian.");
                }

                _context.Veterinarians.Remove(veterinarian);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private bool VeterinarianExists(int id)
        {
            return _context.Veterinarians
                .Any(v => v.Id == id);
        }
    }
}
