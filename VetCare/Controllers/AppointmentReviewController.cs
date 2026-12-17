using Microsoft.AspNetCore.Mvc;
using VetCare.Services;

namespace VetCare.Controllers;

[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class AppointmentReviewController(AppointmentService bookings) : Controller
{
    [HttpPost]
    public Task<IActionResult> Approve([FromRoute] int id) => Decide(id, true, null);

    [HttpPost]
    public Task<IActionResult> Reject([FromRoute] int id, [FromForm] string? reason) =>
        Decide(id, false, reason?.Trim());

    private async Task<IActionResult> Decide(int id, bool approve, string? reason)
    {
        var error = await bookings.DecideAsync(id, User, approve, reason);
        if (error == null) return NotFound();
        if (error.Length != 0) TempData["Error"] = error;
        else TempData["Success"] = approve ? "Randevu onaylandı." : "Randevu reddedildi.";
        return RedirectToAction("Dashboard");
    }
}
