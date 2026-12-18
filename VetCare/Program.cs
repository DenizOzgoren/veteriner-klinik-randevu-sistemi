using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.Services;
using VetCare.Mcp;
using ModelContextProtocol.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var demo = builder.Configuration.GetValue<bool>("VetCareDemo:Enabled");
if (demo && !builder.Environment.IsDevelopment())
    throw new InvalidOperationException("Demo yalnızca Development ortamında kullanılabilir.");
if (demo)
    builder.Services.AddDataProtection().SetApplicationName("VetCare.LocalDemo");

var connectionString = demo
    ? new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
    {
        DataSource = Path.Combine(builder.Environment.ContentRootPath, "VetCare.demo.db")
    }.ToString()
    : builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection bulunamadı.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<VaccinationService>();
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddAuthentication().AddBearerToken("McpMember", options =>
    options.BearerTokenExpiration = TimeSpan.FromMinutes(15));
builder.Services.AddAuthorizationBuilder().AddPolicy("McpMember", policy =>
    policy.AddAuthenticationSchemes("McpMember").RequireAuthenticatedUser().RequireRole("Üye"));
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
    .WithTools<VetCareTools>();

var app = builder.Build();
// Rolleri otomatik oluştur
using (var scope = app.Services.CreateScope())
{
    if (demo)
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();

    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    string[] roles = { "Admin", "Veteriner", "Üye" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
                throw new InvalidOperationException($"Rol oluşturulamadı: {role}");
        }
    }

    if (demo)
        await DemoAdmin.CreateAsync(scope.ServiceProvider);
    else
    {
        await AdminInitializer.CreateAsync(scope.ServiceProvider, app.Logger);
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.Use(async (context, next) =>
{
    var request = context.Request;
    if (demo && (context.Connection.RemoteIpAddress is not { } remote || !System.Net.IPAddress.IsLoopback(remote)
        || request.Host.Host is not ("localhost" or "127.0.0.1" or "[::1]")))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }
    if (request.Path.StartsWithSegments("/mcp") || request.Path.StartsWithSegments("/api/mcp-token"))
    {
        if (!request.IsHttps && (context.Connection.RemoteIpAddress is not { } ip || !System.Net.IPAddress.IsLoopback(ip)))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        if (request.Headers.TryGetValue("Origin", out var origin) &&
            !string.Equals(origin, $"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }
    await next();
});
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();
app.MapMcp("/mcp").RequireAuthorization("McpMember");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
