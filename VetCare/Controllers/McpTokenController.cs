using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace VetCare.Controllers;

[ApiController]
[Authorize(Roles = "Üye")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class McpTokenController(SignInManager<IdentityUser> signIn,
    IOptionsMonitor<BearerTokenOptions> options) : ControllerBase
{
    [HttpPost("api/mcp-token")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Issue()
    {
        var member = await signIn.ValidateSecurityStampAsync(User);
        if (member == null || await signIn.UserManager.IsLockedOutAsync(member) ||
            !await signIn.UserManager.IsInRoleAsync(member, "Üye")) return Forbid();

        var settings = options.Get("McpMember");
        var expires = DateTimeOffset.UtcNow.Add(settings.BearerTokenExpiration);
        var ticket = new AuthenticationTicket(await signIn.CreateUserPrincipalAsync(member),
            new AuthenticationProperties { ExpiresUtc = expires }, "McpMember");
        return Ok(new { accessToken = settings.BearerTokenProtector.Protect(ticket), expiresUtc = expires });
    }
}
