using Microsoft.AspNetCore.Identity;

namespace VetCare.Data;

internal static class DemoAdmin
{
    private const string Email = "b241200064@sakarya.edu.tr";

    internal static async Task CreateAsync(IServiceProvider services)
    {
        var environment = services.GetRequiredService<IWebHostEnvironment>();
        var config = services.GetRequiredService<IConfiguration>();
        if (!environment.IsDevelopment() || !config.GetValue<bool>("VetCareDemo:Enabled"))
            throw new InvalidOperationException("Demo kurulumu etkin değil.");

        var password = Environment.GetEnvironmentVariable("VetCareDemo__Password");
        if (string.IsNullOrWhiteSpace(password)) return;
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var db = services.GetRequiredService<ApplicationDbContext>();
        await using var tx = await db.Database.BeginTransactionAsync();
        if (await users.FindByEmailAsync(Email) != null || await users.FindByNameAsync(Email) != null)
            return;

        // Yalnızca ayrı demo veritabanındaki bu hesap için hazır parola özeti kullanılır.
        // Normal Identity kayıt ve parola değiştirme kuralları aynen korunur.
        var account = new IdentityUser { Email = Email, UserName = Email, EmailConfirmed = true };
        account.PasswordHash = users.PasswordHasher.HashPassword(account, password);
        if (!(await users.CreateAsync(account)).Succeeded ||
            !(await users.AddToRoleAsync(account, "Admin")).Succeeded)
            throw new InvalidOperationException("Demo hesabı oluşturulamadı.");
        await tx.CommitAsync();
    }
}
