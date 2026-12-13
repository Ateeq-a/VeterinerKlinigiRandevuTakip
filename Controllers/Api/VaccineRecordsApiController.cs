
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.DTOs;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Controllers.Api
{
    public class SaveVaccineRecordApiRequest
    {
        [Range(1, int.MaxValue)]
        public int PetId { get; set; }

        [Required]
        [StringLength(100)]
        public string VaccineName { get; set; } = string.Empty;

        public DateTime DateAdministered { get; set; }

        public DateTime NextDoseDate { get; set; }
    }

    [ApiController]
    [Authorize]
    [Route("api/vaccine-records")]
    public class VaccineRecordsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public VaccineRecordsApiController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        private string? GetUserId()
        {
            return User.FindFirstValue(
                ClaimTypes.NameIdentifier);
        }

        private async Task ValidateRequestAsync(
            SaveVaccineRecordApiRequest request,
            string userId)
        {
            bool ownsPet = await _context.Pets.AnyAsync(p =>
                p.Id == request.PetId &&
                p.OwnerId == userId);

            if (!ownsPet)
            {
                ModelState.AddModelError(
                    nameof(request.PetId),
                    "Please select one of your own pets.");
            }

            if (string.IsNullOrWhiteSpace(request.VaccineName))
            {
                ModelState.AddModelError(
                    nameof(request.VaccineName),
                    "Vaccine name is required.");
            }

            if (request.DateAdministered == default ||
                request.DateAdministered.Date > DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(request.DateAdministered),
                    "The vaccination date must be valid and cannot be in the future.");
            }

            if (request.NextDoseDate == default ||
                request.NextDoseDate.Date <=
                request.DateAdministered.Date)
            {
                ModelState.AddModelError(
                    nameof(request.NextDoseDate),
                    "The next dose date must be after the vaccination date.");
            }
        }

        // GET: api/vaccine-records
        // Optional filters:
        // ?petId=1
        // ?filter=upcoming
        // ?filter=overdue
        // ?filter=due-today

        [HttpGet]
        public async Task<IActionResult> GetVaccineRecords(
            [FromQuery] int? petId,
            [FromQuery] string? filter)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var today = DateTime.Today;

            var query = _context.VaccineRecords
                .AsNoTracking()
                .Where(r =>
                    r.Pet != null &&
                    r.Pet.OwnerId == userId);

            // Filter by pet.
            if (petId.HasValue)
            {
                query = query.Where(r =>
                    r.PetId == petId.Value);
            }

            // Filter by next dose status.
            var selectedFilter =
                string.IsNullOrWhiteSpace(filter)
                    ? "all"
                    : filter.Trim().ToLowerInvariant();

            switch (selectedFilter)
            {
                case "all":
                    break;

                case "upcoming":
                    query = query.Where(r =>
                        r.NextDoseDate.Date >= today);
                    break;

                case "overdue":
                    query = query.Where(r =>
                        r.NextDoseDate.Date < today);
                    break;

                case "due-today":
                    query = query.Where(r =>
                        r.NextDoseDate.Date == today);
                    break;

                default:
                    return BadRequest(new
                    {
                        message = "Invalid filter. Use all, upcoming, overdue or due-today."
                    });
            }

            // LINQ projection into DTO.
            var records = await query
                .OrderBy(r => r.NextDoseDate)
                .Select(r => new VaccineRecordDto
                {
                    Id = r.Id,
                    PetId = r.PetId,
                    PetName = r.Pet!.Name,
                    VaccineName = r.VaccineName,
                    DateAdministered = r.DateAdministered,
                    NextDoseDate = r.NextDoseDate,

                    NextDoseStatus =
                        r.NextDoseDate.Date < today
                            ? "Overdue"
                            : r.NextDoseDate.Date == today
                                ? "Due Today"
                                : "Scheduled"
                })
                .ToListAsync();

            return Ok(records);
        }

        // GET: api/vaccine-records/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetVaccineRecord(int id)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var today = DateTime.Today;

            var record = await _context.VaccineRecords
                .AsNoTracking()
                .Where(r =>
                    r.Id == id &&
                    r.Pet != null &&
                    r.Pet.OwnerId == userId)
                .Select(r => new VaccineRecordDto
                {
                    Id = r.Id,
                    PetId = r.PetId,
                    PetName = r.Pet!.Name,
                    VaccineName = r.VaccineName,
                    DateAdministered = r.DateAdministered,
                    NextDoseDate = r.NextDoseDate,

                    NextDoseStatus =
                        r.NextDoseDate.Date < today
                            ? "Overdue"
                            : r.NextDoseDate.Date == today
                                ? "Due Today"
                                : "Scheduled"
                })
                .FirstOrDefaultAsync();

            if (record == null)
            {
                return NotFound(new
                {
                    message = "Vaccine record not found."
                });
            }

            return Ok(record);
        }

        // POST: api/vaccine-records
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRecord(
            [FromBody] SaveVaccineRecordApiRequest request)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            await ValidateRequestAsync(request, userId);

            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            var record = new VaccineRecord
            {
                PetId = request.PetId,
                VaccineName = request.VaccineName.Trim(),
                DateAdministered =
                    request.DateAdministered.Date,
                NextDoseDate =
                    request.NextDoseDate.Date
            };

            _context.VaccineRecords.Add(record);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetVaccineRecord),
                new { id = record.Id },
                new
                {
                    record.Id,
                    record.PetId,
                    record.VaccineName,
                    record.DateAdministered,
                    record.NextDoseDate
                });
        }

        // PUT: api/vaccine-records/5
        [HttpPut("{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRecord(
            int id,
            [FromBody] SaveVaccineRecordApiRequest request)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var record = await _context.VaccineRecords
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.Pet != null &&
                    r.Pet.OwnerId == userId);

            if (record == null)
            {
                return NotFound(new
                {
                    message = "Vaccine record not found."
                });
            }

            await ValidateRequestAsync(request, userId);

            if (!ModelState.IsValid)
                return ValidationProblem(ModelState);

            record.PetId = request.PetId;
            record.VaccineName = request.VaccineName.Trim();
            record.DateAdministered =
                request.DateAdministered.Date;
            record.NextDoseDate =
                request.NextDoseDate.Date;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                record.Id,
                record.PetId,
                record.VaccineName,
                record.DateAdministered,
                record.NextDoseDate
            });
        }

        // DELETE: api/vaccine-records/5
        [HttpDelete("{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRecord(int id)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var record = await _context.VaccineRecords
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.Pet != null &&
                    r.Pet.OwnerId == userId);

            if (record == null)
            {
                return NotFound(new
                {
                    message = "Vaccine record not found."
                });
            }

            _context.VaccineRecords.Remove(record);

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
