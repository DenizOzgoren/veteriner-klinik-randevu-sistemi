using VetCare.Models;

namespace VetCare.Contracts;

public record VeterinarianDto(int Id, string FullName, string Specialties, int ClinicId, string ClinicName);
public record AvailabilityDto(VeterinarianDto Veterinarian, DateOnly Date, IReadOnlyList<TimeOnly> Times);
public record VaccinationDto(int Id, int PetId, string VaccineName, DateOnly VaccinationDate,
    DateOnly? NextDoseDate, string? Notes, string Status);

public record AppointmentDto(int Id, int PetId, int ServiceId, int VeterinarianId,
    DateTime StartTime, DateTime EndTime, int DurationMinutes, decimal Price, string Status)
{
    public static AppointmentDto From(Appointment visit) => new(visit.Id, visit.PetId, visit.ServiceId,
        visit.VeterinarianId, visit.StartTime, visit.EndTime, visit.DurationMinutes, visit.Price, visit.Status.ToString());
}
