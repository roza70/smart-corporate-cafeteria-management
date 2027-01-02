
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using smart_corporate_cafeteria_management.Data;
using smart_corporate_cafeteria_management.Models;
using smart_corporate_cafeteria_management.Configuration;
using smart_corporate_cafeteria_management.Services;

using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

// ==========================================
// QUESTPDF LICENSE
// ==========================================

// Use Community only if you or the organization using
// this software meets QuestPDF Community License eligibility.
QuestPDF.Settings.License = LicenseType.Community;


// ==========================================
// MVC SERVICES
// ==========================================

builder.Services.AddControllersWithViews();

builder.Services.AddScoped<IExpenseManagementService, ExpenseManagementService>();
builder.Services.AddScoped<ISmartAnalyticsService, SmartAnalyticsService>();
builder.Services.AddScoped<IUsdaNutritionService, UsdaNutritionService>();

builder.Services.Configure<RecipioSettings>(
    builder.Configuration.GetSection("Recipio"));

builder.Services.PostConfigure<RecipioSettings>(settings =>
{
    settings.ApiKey = builder.Configuration["Gemini:ApiKey"] ?? string.Empty;
});

builder.Services.Configure<FoodDataCentralSettings>(
    builder.Configuration.GetSection("FoodDataCentral"));

builder.Logging.AddFilter(
    "System.Net.Http.HttpClient.IFoodDataCentralService",
    LogLevel.Warning);

builder.Services.AddHttpClient<IRecipioService, GeminiRecipioService>((services, client) =>
{
    var settings = services.GetRequiredService<
        Microsoft.Extensions.Options.IOptions<RecipioSettings>>().Value;

    client.Timeout = TimeSpan.FromSeconds(
        Math.Clamp(settings.RequestTimeoutSeconds, 10, 120));
});

builder.Services.AddHttpClient<IFoodDataCentralService, FoodDataCentralService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});

builder.Services.AddScoped<IRecipioCafeteriaContextService, RecipioCafeteriaContextService>();
builder.Services.AddScoped<IFoodImageStorageService, FoodImageStorageService>();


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
// TEMPORARY RECIPIO DNS DIAGNOSTIC
// DEVELOPMENT ONLY
// ==========================================

// Remove this diagnostic after Recipio DNS diagnosis.

if (app.Environment.IsDevelopment())
{
    var dnsLogger = app.Services
        .GetRequiredService<ILoggerFactory>()
        .CreateLogger("RecipioDnsDiagnostic");

    var dnsTimer = System.Diagnostics.Stopwatch.StartNew();

    var httpProxyPresent =
        !string.IsNullOrWhiteSpace(
            Environment.GetEnvironmentVariable("HTTP_PROXY"));

    var httpsProxyPresent =
        !string.IsNullOrWhiteSpace(
            Environment.GetEnvironmentVariable("HTTPS_PROXY"));

    var allProxyPresent =
        !string.IsNullOrWhiteSpace(
            Environment.GetEnvironmentVariable("ALL_PROXY"));

    try
    {
        var addresses = await System.Net.Dns.GetHostAddressesAsync(
            "generativelanguage.googleapis.com");

        dnsTimer.Stop();

        dnsLogger.LogInformation(
            "TEMP Recipio DNS diagnostic: success; addresses={ResolvedAddresses}; elapsedMilliseconds={ElapsedMilliseconds}; HTTP_PROXY present={HttpProxyPresent}; HTTPS_PROXY present={HttpsProxyPresent}; ALL_PROXY present={AllProxyPresent}.",
            string.Join(", ", addresses.Select(address => address.ToString())),
            dnsTimer.ElapsedMilliseconds,
            httpProxyPresent,
            httpsProxyPresent,
            allProxyPresent);
    }
    catch (Exception exception)
    {
        dnsTimer.Stop();

        dnsLogger.LogWarning(
            "TEMP Recipio DNS diagnostic: failure; exceptionType={ExceptionType}; innerExceptionType={InnerExceptionType}; elapsedMilliseconds={ElapsedMilliseconds}; HTTP_PROXY present={HttpProxyPresent}; HTTPS_PROXY present={HttpsProxyPresent}; ALL_PROXY present={AllProxyPresent}.",
            exception.GetType().Name,
            exception.InnerException?.GetType().Name ?? "none",
            dnsTimer.ElapsedMilliseconds,
            httpProxyPresent,
            httpsProxyPresent,
            allProxyPresent);
    }
}


// ==========================================
// SEED ROLES AND ADMIN
// ==========================================

await IdentityRoleSeeder.SeedRolesAsync(app.Services);

await IdentityAdminSeeder.SeedAdminAsync(app.Services);

if (app.Environment.IsDevelopment() &&
    app.Configuration.GetValue<bool>("SampleDataSeed:Enabled"))
{
    await SampleDataSeeder.SeedAsync(app.Services);
}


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
    if (context.User.Identity?.IsAuthenticated == true)
    {
        var path = context.Request.Path;

        // Allow password change, logout and access denied pages.
        bool isAllowedPath =
            path.StartsWithSegments(
                "/Account/ChangePassword",
                StringComparison.OrdinalIgnoreCase)
            ||
            path.StartsWithSegments(
                "/Account/Logout",
                StringComparison.OrdinalIgnoreCase)
            ||
            path.StartsWithSegments(
                "/Account/AccessDenied",
                StringComparison.OrdinalIgnoreCase);

        // Allow static assets such as CSS, JS and images.
        bool isStaticAsset =
            System.IO.Path.HasExtension(
                path.Value ?? string.Empty);

        if (!isAllowedPath && !isStaticAsset)
        {
            var userManager = context.RequestServices
                .GetRequiredService<UserManager<ApplicationUser>>();

            var user = await userManager.GetUserAsync(
                context.User);

            // Force temporary-password users to change password.
            if (user != null && user.MustChangePassword)
            {
                context.Response.Redirect(
                    "/Account/ChangePassword");

                return;
            }
        }
    }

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
