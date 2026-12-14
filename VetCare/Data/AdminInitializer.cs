using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetCare.Data;

public static class AdminInitializer
{
    public static async Task CreateAsync(IServiceProvider services, ILogger logger)
    {
        var email = Environment.GetEnvironmentVariable("VetCareAdmin__Email")?.Trim();
        var password = Environment.GetEnvironmentVariable("VetCareAdmin__Password");
        if (string.IsNullOrEmpty(email) && string.IsNullOrEmpty(password))
            return;

        if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email)
            || string.IsNullOrWhiteSpace(password) || password.Length < 12)
            throw new InvalidOperationException("Admin için geçerli e-posta ve en az 12 karakterlik parola gerekli.");

        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var db = services.GetRequiredService<ApplicationDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Mevcut bir hesabı yapılandırma yoluyla yükseltme veya parolasını değiştirme.
        var existing = await users.FindByNameAsync(email) ?? await users.FindByEmailAsync(email);
        if (existing != null)
        {
            if (!await users.IsInRoleAsync(existing, "Admin"))
                logger.LogWarning("Admin adresi kullanımda. Mevcut hesaba yetki verilmedi.");
            return;
        }

        var admin = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await users.CreateAsync(admin, password);
        if (result.Succeeded)
            result = await users.AddToRoleAsync(admin, "Admin");

        if (!result.Succeeded)
            throw new InvalidOperationException("Admin oluşturulamadı: " +
                string.Join(", ", result.Errors.Select(error => error.Code)));

        await transaction.CommitAsync();
        logger.LogInformation("Yeni Admin hesabı oluşturuldu.");
    }
}
