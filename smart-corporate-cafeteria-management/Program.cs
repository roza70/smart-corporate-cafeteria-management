
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;

var builder = WebApplication.CreateBuilder(args);

// MVC Services
builder.Services.AddControllersWithViews();

// Database Connection
builder.Services.AddDbContext<CafeteriaDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity Configuration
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

// Login and Access Denied Paths
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

var app = builder.Build();

// Seed Roles and Admin
await IdentityRoleSeeder.SeedRolesAsync(app.Services);
await IdentityAdminSeeder.SeedAdminAsync(app.Services);

// HTTP Request Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();

// Global First Login Password Protection
app.Use(async (context, next) =>
{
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

        if (!isAllowedPath && !isStaticAsset)
        {
            var userManager = context.RequestServices
                .GetRequiredService<UserManager<ApplicationUser>>();

            var user = await userManager.GetUserAsync(
                context.User);

            if (user != null && user.MustChangePassword)
            {
                context.Response.Redirect(
                    "/Account/ChangePassword");

                return;
            }
        }
    }

    await next();
});

app.UseAuthorization();

app.MapStaticAssets();

// Default Page: Public Landing Page
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
