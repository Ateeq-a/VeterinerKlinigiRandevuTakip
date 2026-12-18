
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VeterinerKlinigiRandevuTakip.Models;

namespace VeterinerKlinigiRandevuTakip.Data
{
    public static class ClinicDataSeeder
    {
        private sealed record ServiceSeed(
            string Name,
            string Description,
            int DurationMinutes,
            decimal Price);

        private sealed record VeterinarianSeed(
            string FullName,
            string Specialization,
            string PhoneNumber,
            string Email,
            string[] ServiceNames);

        private static readonly ServiceSeed[] ServicesToCreate =
        {
            new(
                "General Examination",
                "Complete physical examination for pets.",
                30,
                600m),

            new(
                "Vaccination",
                "Routine vaccination and immunization.",
                20,
                450m),

            new(
                "Dental Cleaning",
                "Professional dental examination and cleaning.",
                60,
                1200m),

            new(
                "Grooming",
                "Professional pet grooming and hygiene.",
                45,
                500m),

            new(
                "Laboratory Tests",
                "Routine laboratory testing and diagnostics.",
                30,
                800m),

            new(
                "Surgical Consultation",
                "Pre-surgical examination and consultation.",
                45,
                900m),

            new(
                "Parasite Prevention",
                "Flea, tick and internal parasite prevention.",
                15,
                350m)
        };

        private static readonly VeterinarianSeed[] VeterinariansToCreate =
        {
            new(
                "Elif Demir",
                "Preventive Medicine and Vaccination",
                "05550000002",
                "elif.demir@example.com",
                new[]
                {
                    "General Examination",
                    "Vaccination",
                    "Laboratory Tests",
                    "Parasite Prevention"
                }),

            new(
                "Mehmet Kaya",
                "Surgery and Orthopedics",
                "05550000003",
                "mehmet.kaya@example.com",
                new[]
                {
                    "General Examination",
                    "Surgical Consultation",
                    "Laboratory Tests"
                }),

            new(
                "Zeynep Arslan",
                "Dentistry and Diagnostic Imaging",
                "05550000004",
                "zeynep.arslan@example.com",
                new[]
                {
                    "General Examination",
                    "Dental Cleaning",
                    "Laboratory Tests",
                    "Grooming"
                })
        };

        public static async Task SeedAsync(IServiceProvider services)
        {
            await using var scope = services.CreateAsyncScope();

            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            await using var transaction =
                await db.Database.BeginTransactionAsync();

            // Find the existing clinic.
            var clinics = await db.Clinics
                .OrderBy(c => c.Id)
                .Take(2)
                .ToListAsync();

            if (clinics.Count != 1)
            {
                throw new InvalidOperationException(
                    "Expected exactly one clinic. No clinic data was changed.");
            }

            var clinic = clinics[0];

            // Update the clinic name without changing its other details.
            clinic.Name = "VetCare Veterinary Clinic";

            // Preserve existing clinic working hours.
            var clinicHours = await db.ClinicWorkingHours
                .Where(h => h.ClinicId == clinic.Id)
                .OrderBy(h => h.DayOfWeek)
                .ToListAsync();

            if (clinicHours.Count == 0)
            {
                throw new InvalidOperationException(
                    "Clinic working hours were not found. " +
                    "Please configure them before running the seeder.");
            }

            // Add missing services only.
            var existingServices = await db.Services
                .Where(s => s.ClinicId == clinic.Id)
                .ToListAsync();

            var servicesByName =
                new Dictionary<string, Service>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (var existingService in existingServices)
            {
                if (!servicesByName.ContainsKey(existingService.Name))
                {
                    servicesByName.Add(
                        existingService.Name,
                        existingService);
                }
            }

            foreach (var definition in ServicesToCreate)
            {
                if (servicesByName.ContainsKey(definition.Name))
                {
                    continue;
                }

                var service = new Service
                {
                    Name = definition.Name,
                    Description = definition.Description,
                    DurationMinutes = definition.DurationMinutes,
                    Price = definition.Price,
                    ClinicId = clinic.Id,
                    IsActive = true
                };

                db.Services.Add(service);
                servicesByName.Add(definition.Name, service);
            }

            await db.SaveChangesAsync();

            // Add missing veterinarians only.
            var existingVeterinarians =
                await db.Veterinarians
                    .Where(v => v.ClinicId == clinic.Id)
                    .ToListAsync();

            var veterinariansByName =
                new Dictionary<string, Veterinarian>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (var existingVeterinarian in existingVeterinarians)
            {
                if (!veterinariansByName.ContainsKey(
                        existingVeterinarian.FullName))
                {
                    veterinariansByName.Add(
                        existingVeterinarian.FullName,
                        existingVeterinarian);
                }
            }

            foreach (var definition in VeterinariansToCreate)
            {
                if (veterinariansByName.ContainsKey(
                        definition.FullName))
                {
                    continue;
                }

                var veterinarian = new Veterinarian
                {
                    FullName = definition.FullName,
                    Specialization = definition.Specialization,
                    PhoneNumber = definition.PhoneNumber,
                    Email = definition.Email,
                    ClinicId = clinic.Id,
                    IsActive = true,

                    // These doctors are profiles only.
                    // No Identity login accounts are created.
                    IdentityUserId = null
                };

                db.Veterinarians.Add(veterinarian);

                veterinariansByName.Add(
                    definition.FullName,
                    veterinarian);
            }

            await db.SaveChangesAsync();

            // Create working schedules based on clinic hours.
            var allVeterinarians = await db.Veterinarians
                .Where(v => v.ClinicId == clinic.Id)
                .OrderBy(v => v.Id)
                .ToListAsync();

            foreach (var veterinarian in allVeterinarians)
            {
                var existingDays =
                    await db.VeterinarianAvailabilities
                        .Where(a =>
                            a.VeterinarianId == veterinarian.Id)
                        .Select(a => a.DayOfWeek)
                        .ToListAsync();

                foreach (var clinicHour in clinicHours)
                {
                    if (existingDays.Contains(clinicHour.DayOfWeek))
                    {
                        continue;
                    }

                    db.VeterinarianAvailabilities.Add(
                        new VeterinarianAvailability
                        {
                            VeterinarianId = veterinarian.Id,
                            DayOfWeek = clinicHour.DayOfWeek,
                            StartTime = clinicHour.OpeningTime,
                            EndTime = clinicHour.ClosingTime,
                            IsAvailable = !clinicHour.IsClosed
                        });
                }
            }

            await db.SaveChangesAsync();

            // Preserve the original veterinarian (Ahmed).
            var originalVeterinarian = allVeterinarians.FirstOrDefault();

            if (originalVeterinarian == null)
            {
                throw new InvalidOperationException(
                    "The existing veterinarian was not found.");
            }

            // Assign services to the original veterinarian.
            var assignments =
                new List<(Veterinarian Veterinarian, string[] ServiceNames)>
                {
                    (
                        originalVeterinarian,
                        new[]
                        {
                            "General Examination",
                            "Vaccination",
                            "Parasite Prevention"
                        }
                    )
                };

            // Assign services to the new veterinarians.
            foreach (var definition in VeterinariansToCreate)
            {
                assignments.Add(
                    (
                        veterinariansByName[definition.FullName],
                        definition.ServiceNames
                    ));
            }

            // Create missing veterinarian-service relationships.
            foreach (var assignment in assignments)
            {
                foreach (var serviceName in assignment.ServiceNames)
                {
                    if (!servicesByName.TryGetValue(
                            serviceName,
                            out var service))
                    {
                        throw new InvalidOperationException(
                            $"Service not found: {serviceName}");
                    }

                    var alreadyAssigned =
                        await db.VeterinarianServices.AnyAsync(
                            vs =>
                                vs.VeterinarianId ==
                                    assignment.Veterinarian.Id &&
                                vs.ServiceId == service.Id);

                    if (alreadyAssigned)
                    {
                        continue;
                    }

                    db.VeterinarianServices.Add(
                        new VeterinarianService
                        {
                            VeterinarianId =
                                assignment.Veterinarian.Id,

                            ServiceId = service.Id
                        });
                }
            }

            await db.SaveChangesAsync();

            await transaction.CommitAsync();

            Console.WriteLine(
                "VetCare clinic data setup completed successfully.");

            Console.WriteLine(
                $"Clinic: {clinic.Name}");

            Console.WriteLine(
                $"Veterinarians: {allVeterinarians.Count}");

            Console.WriteLine(
                $"Services: {servicesByName.Count}");
        }
    }
}
