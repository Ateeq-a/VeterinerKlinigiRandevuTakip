
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Controllers.Api
{
    public class SavePetApiRequest
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Species { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Breed { get; set; } = string.Empty;

        public DateTime BirthDate { get; set; }

        [Range(typeof(decimal), "0", "999999.99")]
        public decimal WeightKg { get; set; }
    }

    [ApiController]
    [Authorize]
    [Route("api/pets")]
    public class PetsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public PetsApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string? GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        private void ValidateRequest(SavePetApiRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                ModelState.AddModelError(
                    nameof(request.Name),
                    "Pet name is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Species))
            {
                ModelState.AddModelError(
                    nameof(request.Species),
                    "Species is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Breed))
            {
                ModelState.AddModelError(
                    nameof(request.Breed),
                    "Breed is required.");
            }

            if (request.BirthDate == default ||
                request.BirthDate.Date > DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(request.BirthDate),
                    "Please enter a valid birth date.");
            }
        }

        // GET: api/pets
        [HttpGet]
        public async Task<IActionResult> GetPets()
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var pets = await _context.Pets
                .AsNoTracking()
                .Where(p => p.OwnerId == userId)
                .OrderBy(p => p.Name)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Species,
                    p.Breed,
                    p.BirthDate,
                    p.WeightKg,
                    p.PhotoPath
                })
                .ToListAsync();

            return Ok(pets);
        }

        // GET: api/pets/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetPet(int id)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var pet = await _context.Pets
                .AsNoTracking()
                .Where(p =>
                    p.Id == id &&
                    p.OwnerId == userId)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Species,
                    p.Breed,
                    p.BirthDate,
                    p.WeightKg,
                    p.PhotoPath
                })
                .FirstOrDefaultAsync();

            if (pet == null)
                return NotFound(new
                {
                    message = "Pet not found."
                });

            return Ok(pet);
        }

        // POST: api/pets
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePet(
            [FromBody] SavePetApiRequest request)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            ValidateRequest(request);

            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var pet = new Pet
            {
                Name = request.Name.Trim(),
                Species = request.Species.Trim(),
                Breed = request.Breed.Trim(),
                BirthDate = request.BirthDate,
                WeightKg = request.WeightKg,
                OwnerId = userId
            };

            _context.Pets.Add(pet);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetPet),
                new { id = pet.Id },
                new
                {
                    pet.Id,
                    pet.Name,
                    pet.Species,
                    pet.Breed,
                    pet.BirthDate,
                    pet.WeightKg,
                    pet.PhotoPath
                });
        }

        // PUT: api/pets/5
        [HttpPut("{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePet(
            int id,
            [FromBody] SavePetApiRequest request)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var pet = await _context.Pets
                .FirstOrDefaultAsync(p =>
                    p.Id == id &&
                    p.OwnerId == userId);

            if (pet == null)
                return NotFound(new
                {
                    message = "Pet not found."
                });

            ValidateRequest(request);

            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            pet.Name = request.Name.Trim();
            pet.Species = request.Species.Trim();
            pet.Breed = request.Breed.Trim();
            pet.BirthDate = request.BirthDate;
            pet.WeightKg = request.WeightKg;

            // OwnerId and PhotoPath are not changed here.
            await _context.SaveChangesAsync();

            return Ok(new
            {
                pet.Id,
                pet.Name,
                pet.Species,
                pet.Breed,
                pet.BirthDate,
                pet.WeightKg,
                pet.PhotoPath
            });
        }

        // DELETE: api/pets/5
        [HttpDelete("{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePet(int id)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var pet = await _context.Pets
                .FirstOrDefaultAsync(p =>
                    p.Id == id &&
                    p.OwnerId == userId);

            if (pet == null)
                return NotFound(new
                {
                    message = "Pet not found."
                });

            bool hasAppointments =
                await _context.Appointments.AnyAsync(a =>
                    a.PetId == id);

            bool hasVaccineRecords =
                await _context.VaccineRecords.AnyAsync(v =>
                    v.PetId == id);

            if (hasAppointments || hasVaccineRecords)
            {
                return Conflict(new
                {
                    message =
                        "This pet has appointment or vaccine records and cannot be deleted."
                });
            }

            _context.Pets.Remove(pet);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
