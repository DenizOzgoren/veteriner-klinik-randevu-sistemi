using VetCare.Models;

namespace VetCare.ViewModels;

public record VeterinerDashboard(
    bool Active,
    List<Appointment> Pending,
    List<Appointment> Approved,
    List<VeterinarianAvailability> Hours);
