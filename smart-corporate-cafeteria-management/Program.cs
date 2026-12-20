
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Configuration;
using smart_corporate_cafeteria_management.Services;

var builder = WebApplication.CreateBuilder(args);


// ==========================================
// SSLCOMMERZ CONFIGURATION DIAGNOSTIC
// ==========================================

var sslConfig = builder.Configuration.GetSection("SslCommerz");

var storeId = sslConfig["StoreId"];
var storePassword = sslConfig["StorePassword"];

Console.WriteLine("===== PASSWORD FORMAT CHECK =====");
Console.WriteLine($"Password Loaded: {!string.IsNullOrEmpty(storePassword)}");
Console.WriteLine($"Password Length: {storePassword?.Length ?? 0}");
Console.WriteLine($"Contains Leading/Trailing Spaces: {storePassword != storePassword?.Trim()}");
Console.WriteLine("=================================");

Console.WriteLine("===== CREDENTIAL FORMAT CHECK =====");
Console.WriteLine($"Store ID Length: {storeId?.Length ?? 0}");
Console.WriteLine($"Store ID Has Outer Spaces: {storeId != storeId?.Trim()}");
Console.WriteLine($"Password Length: {storePassword?.Length ?? 0}");
Console.WriteLine($"Password Has Outer Spaces: {storePassword != storePassword?.Trim()}");
Console.WriteLine("===================================");

Console.WriteLine("===== SSLCOMMERZ CONFIG TEST =====");
Console.WriteLine("Store ID Loaded: " +
    !string.IsNullOrWhiteSpace(sslConfig["StoreId"]));
Console.WriteLine("Store Password Loaded: " +
    !string.IsNullOrWhiteSpace(sslConfig["StorePassword"]));
Console.WriteLine("Gateway URL: " + sslConfig["BaseUrl"]);
Console.WriteLine("=================================");


// ==========================================
// MVC SERVICES
// ==========================================

builder.Services.AddControllersWithViews();


// ==========================================
// DATABASE CONNECTION
// ==========================================

builder.Services.AddDbContext<CafeteriaDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));


// ==========================================
// ASP.NET CORE IDENTITY CONFIGURATION
// ==========================================

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.User.RequireUniqueEmail = true;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<CafeteriaDbContext>()
    .AddDefaultTokenProviders();


// ==========================================
// LOGIN AND ACCESS DENIED PATHS
// ==========================================

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});


// ==========================================
// SSLCOMMERZ CONFIGURATION
// ==========================================

builder.Services.Configure<SslCommerzSettings>(
    builder.Configuration.GetSection("SslCommerz"));


// ==========================================
// SSLCOMMERZ PAYMENT SERVICE
// ==========================================

builder.Services.AddHttpClient<SslCommerzService>();


// ==========================================
// BUILD APPLICATION
// ==========================================

var app = builder.Build();


// ==========================================
// SEED ROLES AND ADMIN
// ==========================================

await IdentityRoleSeeder.SeedRolesAsync(app.Services);

await IdentityAdminSeeder.SeedAdminAsync(app.Services);


// ==========================================
// HTTP REQUEST PIPELINE
// ==========================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();


// ==========================================
// STATIC FILES
// ==========================================

// Added for runtime uploaded profile photos
app.UseStaticFiles();

app.MapStaticAssets();


// ==========================================
// AUTHENTICATION
// ==========================================

app.UseAuthentication();


// ==========================================
// GLOBAL FIRST LOGIN PASSWORD PROTECTION
// ==========================================

app.Use(async (HttpContext context, RequestDelegate next) =>
{
    // Check whether the user is authenticated
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var path = context.Request.Path;

        // Allow password change and logout
        bool isAllowedPath =
            path.StartsWithSegments(
                "/Account/ChangePassword",
                StringComparison.OrdinalIgnoreCase)
            ||
            path.StartsWithSegments(
                "/Account/Logout",
                StringComparison.OrdinalIgnoreCase);

        // Allow CSS, JavaScript, images and other static assets
        bool isStaticAsset =
            System.IO.Path.HasExtension(
                path.Value ?? string.Empty);

        // Check other application requests
        if (!isAllowedPath && !isStaticAsset)
        {
            var userManager = context.RequestServices
                .GetRequiredService<UserManager<ApplicationUser>>();

            var user = await userManager.GetUserAsync(
                context.User);

            // Force temporary-password users to change password
            if (user != null && user.MustChangePassword)
            {
                context.Response.Redirect(
                    "/Account/ChangePassword");

                return;
            }
        }
    }

    // Continue to the next middleware
    await next(context);
});


// ==========================================
// AUTHORIZATION
// ==========================================

app.UseAuthorization();


// ==========================================
// DEFAULT ROUTE
// ==========================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");


// ==========================================
// RUN APPLICATION
// ==========================================

app.Run();
