using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;

namespace VetCare.Controllers;

[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
public abstract class ManagementController(ApplicationDbContext db) : Controller
{
    protected ApplicationDbContext Db => db;

    // SQLite lower() Türkçe büyük harflerin tümünü dönüştürmez.
    protected static bool Matches(string? query, params string[] fields)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        var comparison = System.Globalization.CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
        return fields.Any(field => comparison.IndexOf(field, query.Trim(),
            System.Globalization.CompareOptions.IgnoreCase) >= 0);
    }

    protected async Task ClinicsAsync(int? selected = null)
    {
        ViewBag.Clinics = new SelectList(await Db.Clinics.OrderBy(x => x.Name).ToListAsync(),
            "Id", "Name", selected);
    }

    protected IActionResult Notice(string message, int? id = null, bool error = false)
    {
        TempData[error ? "Error" : "Success"] = message;
        return RedirectToAction(id.HasValue ? "Details" : "Index", new { id });
    }

    protected void Error(string message) => ModelState.AddModelError("", message);
}
