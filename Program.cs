using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var isBehindRailwayProxy = !string.IsNullOrWhiteSpace(
    builder.Configuration["RAILWAY_PUBLIC_DOMAIN"]);

builder.Services.AddControllersWithViews();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RegistrationService>();

if (isBehindRailwayProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders =
            ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;

    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;

    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

var app = builder.Build();

if (isBehindRailwayProxy)
{
    app.UseForwardedHeaders();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

var isProductionSeedEnabled = string.Equals(
    builder.Configuration["SeedData:Enabled"],
    "true",
    StringComparison.OrdinalIgnoreCase);

if (app.Environment.IsDevelopment() || isProductionSeedEnabled)
{
    if (!app.Environment.IsDevelopment())
    {
        var requiredSeedAccountSettings = new[]
        {
            "SeedAccounts:Administrator:Email",
            "SeedAccounts:Administrator:Password",
            "SeedAccounts:Organizer:Email",
            "SeedAccounts:Organizer:Password"
        };

        if (requiredSeedAccountSettings.Any(
                setting => string.IsNullOrWhiteSpace(builder.Configuration[setting])))
        {
            throw new InvalidOperationException(
                "Production seeding is enabled, but one or more SeedAccounts settings are missing.");
        }
    }

    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<ApplicationDbContext>();

    await DbInitializer.SeedAsync(context);
    await IdentitySeedData.SeedAsync(services, builder.Configuration);
}

app.Run();

public partial class Program
{
}
