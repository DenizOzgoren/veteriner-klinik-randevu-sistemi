using System.Security.Claims;

namespace VetCare.Controllers;

public static class PanelRoutes
{
    public static string? ControllerFor(ClaimsPrincipal user) =>
        user.IsInRole("Admin") ? "Admin" :
        user.IsInRole("Veteriner") ? "Veteriner" :
        user.IsInRole("Üye") ? "Uye" : null;
}
