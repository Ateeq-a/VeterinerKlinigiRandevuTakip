
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiRandevuTakip.Data;
using VeterinerKlinigiRandevuTakip.Services;

namespace VeterinerKlinigiRandevuTakip.Controllers.Api
{
    public class SaveAppointmentApiRequest
    {
        [Range(1, int.MaxValue)]
        public int PetId { get; set; }

        [Range(1, int.MaxValue)]
        public int VeterinarianId { get; set; }

        [Range(1, int.MaxValue)]
        public int ServiceId { get; set; }

        public DateTime AppointmentDate { get; set; }
    }

    [ApiController]
    [Authorize]
    [Route("api/appointments")]
    public class AppointmentsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IVeterinaryClinicService _clinicService;

        public AppointmentsApiController(
            ApplicationDbContext context,
            IVeterinaryClinicService clinicService)
        {
            _context = context;
            _clinicService = clinicService;
        }

        private string? GetUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        [HttpGet]
        public async Task<IActionResult> GetAppointments(
            CancellationToken cancellationToken)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var appointments = await _context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.Pet != null &&
                    a.Pet.OwnerId == userId)
                .OrderByDescending(a => a.AppointmentDate)
                .Select(a => new
                {
                    a.Id,
                    a.PetId,
                    PetName = a.Pet!.Name,
                    a.VeterinarianId,
                    VeterinarianName = a.Veterinarian != null
                        ? a.Veterinarian.FullName
                        : "Unknown",
                    a.ServiceId,
                    ServiceName = a.Service != null
                        ? a.Service.Name
                        : "Unknown",
                    a.AppointmentDate,
                    a.DurationMinutes,
                    a.Price,
                    a.Status,
                    a.ExaminationNote
                })
                .ToListAsync(cancellationToken);

            return Ok(appointments);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetAppointment(
            int id,
            CancellationToken cancellationToken)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var appointment = await _context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.Id == id &&
                    a.Pet != null &&
                    a.Pet.OwnerId == userId)
                .Select(a => new
                {
                    a.Id,
                    a.PetId,
                    PetName = a.Pet!.Name,
                    a.VeterinarianId,
                    VeterinarianName = a.Veterinarian != null
                        ? a.Veterinarian.FullName
                        : "Unknown",
                    a.ServiceId,
                    ServiceName = a.Service != null
                        ? a.Service.Name
                        : "Unknown",
                    a.AppointmentDate,
                    a.DurationMinutes,
                    a.Price,
                    a.Status,
                    a.ExaminationNote
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (appointment == null)
                return NotFound(new
                {
                    message = "Appointment not found."
                });

            return Ok(appointment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAppointment(
            [FromBody] SaveAppointmentApiRequest request,
            CancellationToken cancellationToken)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var result = await _clinicService.CreateAppointmentAsync(
                userId,
                request.PetId,
                request.VeterinarianId,
                request.ServiceId,
                request.AppointmentDate,
                cancellationToken);

            if (!result.Success || !result.AppointmentId.HasValue)
            {
                ModelState.AddModelError(
                    string.Empty,
                    result.Message);

                return ValidationProblem(ModelState);
            }

            var createdAppointment = await _context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.Id == result.AppointmentId.Value &&
                    a.Pet != null &&
                    a.Pet.OwnerId == userId)
                .Select(a => new
                {
                    a.Id,
                    a.PetId,
                    a.VeterinarianId,
                    a.ServiceId,
                    a.AppointmentDate,
                    a.DurationMinutes,
                    a.Price,
                    a.Status
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (createdAppointment == null)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message = "The appointment was created but could not be retrieved."
                    });
            }

            return CreatedAtAction(
                nameof(GetAppointment),
                new { id = createdAppointment.Id },
                createdAppointment);
        }

        [HttpPut("{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAppointment(
            int id,
            [FromBody] SaveAppointmentApiRequest request,
            CancellationToken cancellationToken)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var result = await _clinicService.UpdateAppointmentAsync(
                userId,
                id,
                request.PetId,
                request.VeterinarianId,
                request.ServiceId,
                request.AppointmentDate,
                cancellationToken);

            if (!result.Success)
            {
                if (result.Message == "Appointment not found.")
                    return NotFound(new { message = result.Message });

                if (result.Message.StartsWith(
                    "Only pending or confirmed appointments",
                    StringComparison.Ordinal))
                {
                    return Conflict(new { message = result.Message });
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.Message);

                return ValidationProblem(ModelState);
            }

            var updatedAppointment = await _context.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.Id == id &&
                    a.Pet != null &&
                    a.Pet.OwnerId == userId)
                .Select(a => new
                {
                    a.Id,
                    a.PetId,
                    a.VeterinarianId,
                    a.ServiceId,
                    a.AppointmentDate,
                    a.DurationMinutes,
                    a.Price,
                    a.Status
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (updatedAppointment == null)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message = "The appointment was updated but could not be retrieved."
                    });
            }

            return Ok(updatedAppointment);
        }

        [HttpDelete("{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelAppointment(
            int id,
            CancellationToken cancellationToken)
        {
            var userId = GetUserId();

            if (userId == null)
                return Unauthorized();

            var result = await _clinicService.CancelAppointmentAsync(
                userId,
                id,
                cancellationToken);

            if (!result.Success)
            {
                if (result.Message == "Appointment not found.")
                    return NotFound(new { message = result.Message });

                if (result.Message.StartsWith(
                    "Only pending or confirmed appointments",
                    StringComparison.Ordinal))
                {
                    return Conflict(new { message = result.Message });
                }

                ModelState.AddModelError(
                    string.Empty,
                    result.Message);

                return ValidationProblem(ModelState);
            }

            return Ok(new
            {
                id = result.AppointmentId,
                status = "Cancelled",
                message = result.Message
            });
        }
    }
}
