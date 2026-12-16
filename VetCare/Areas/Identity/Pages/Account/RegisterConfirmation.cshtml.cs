using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VetCare.Areas.Identity.Pages.Account;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class RegisterConfirmationModel(IWebHostEnvironment environment) : PageModel
{
    public string? EmailConfirmationUrl { get; private set; }

    public void OnGet()
    {
        if (environment.IsDevelopment())
            EmailConfirmationUrl = TempData["ConfirmationLink"] as string;
    }
}
