using System.Security.Claims;
using System.Text.Json;
using System.Net.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Services;

namespace VeterinerKlinigiRandevuTakip.Controllers
{
    [Authorize(Roles = "Member")]
    public class AiAssistantController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAiAssistantService _aiAssistantService;
        private readonly ILogger<AiAssistantController> _logger;

        public AiAssistantController(
            ApplicationDbContext context,
            IAiAssistantService aiAssistantService,
            ILogger<AiAssistantController> logger)
        {
            _context = context;
            _aiAssistantService = aiAssistantService;
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ask(
            [FromForm] string? question,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                return BadRequest(new
                {
                    error = "question_required"
                });
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(userId))
            {
                return Unauthorized();
            }

            try
            {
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
                        p.WeightKg
                    })
                    .ToListAsync(cancellationToken);

                var petIds = pets
                    .Select(p => p.Id)
                    .ToArray();

                var appointments = await _context.Appointments
                    .AsNoTracking()
                    .Where(a => petIds.Contains(a.PetId))
                    .OrderByDescending(a => a.AppointmentDate)
                    .Take(100)
                    .Select(a => new
                    {
                        PetName = a.Pet!.Name,
                        a.AppointmentDate,
                        a.DurationMinutes,
                        a.Price,
                        a.Status,
                        a.ExaminationNote
                    })
                    .ToListAsync(cancellationToken);

                var vaccinations = await _context.VaccineRecords
                    .AsNoTracking()
                    .Where(v => petIds.Contains(v.PetId))
                    .OrderBy(v => v.NextDoseDate)
                    .Take(100)
                    .Select(v => new
                    {
                        PetName = v.Pet!.Name,
                        v.VaccineName,
                        v.DateAdministered,
                        v.NextDoseDate
                    })
                    .ToListAsync(cancellationToken);

                var services = await _context.Services
                    .AsNoTracking()
                    .Where(s => s.IsActive)
                    .OrderBy(s => s.Name)
                    .Select(s => new
                    {
                        s.Id,
                        s.Name,
                        s.Description,
                        s.DurationMinutes,
                        s.Price
                    })
                    .ToListAsync(cancellationToken);

                var userData = new
                {
                    GeneratedAt = DateTimeOffset.Now,
                    Pets = pets,
                    Appointments = appointments,
                    Vaccinations = vaccinations,
                    Services = services
                };

                var userDataJson = JsonSerializer.Serialize(
                    userData,
                    new JsonSerializerOptions(
                        JsonSerializerDefaults.Web));

                var answer = await _aiAssistantService.GenerateAnswerAsync(
                    question.Trim(),
                    userDataJson,
                    userId,
                    cancellationToken);

                return Json(new
                {
                    answer
                });
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(
                    ex,
                    "AI or MCP connection failed.");

                return StatusCode(502, new
                {
                    error = "ai_provider_unavailable"
                });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(
                    ex,
                    "AI assistant configuration or execution error.");

                return StatusCode(502, new
                {
                    error = "ai_provider_error"
                });
            }
        }
    }
}