using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OnlineExamsSystem.Data;
using OnlineExamsSystem.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure static config helpers from appsettings.json
DbConfig.Configure(builder.Configuration);
EmailService.Configure(builder.Configuration);

// Persist DataProtection keys inside project App_Data so cookies/antiforgery work reliably without AppData permission issues
var keysDir = new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "DataProtectionKeys"));
keysDir.Create();
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(keysDir)
    .SetApplicationName("OnlineExamsSystem");

// MVC + Session + HttpContextAccessor
builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(4);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.LogoutPath = "/Account/Logout";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

// Register application services
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ExamService>();
builder.Services.AddScoped<VenueService>();
builder.Services.AddScoped<ScheduleService>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<ReportService>();

string configuredUrl = builder.Configuration["ServerSettings:Url"] ?? "http://localhost:5050";
if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls(configuredUrl);
}

var app = builder.Build();

// Wire per-request HttpContextAccessor into SessionManager
SessionManager.Configure(app.Services.GetRequiredService<IHttpContextAccessor>());

// Ensure XAMPP MySQL database & schema exist on startup
if (DatabaseHelper.TestConnection(out string dbErr))
{
    DatabaseHelper.EnsureDatabaseAndTables();
}
else
{
    Console.WriteLine($"[Database Warning] Could not connect to MySQL: {dbErr}");
    Console.WriteLine("Please ensure XAMPP Control Panel -> MySQL (port 3306) is running.");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Automatically launch the user's default web browser once the localhost server is listening
bool autoOpen = !string.Equals(Environment.GetEnvironmentVariable("DISABLE_AUTO_BROWSER"), "true", StringComparison.OrdinalIgnoreCase)
    && !string.Equals(builder.Configuration["ServerSettings:AutoOpenBrowser"], "false", StringComparison.OrdinalIgnoreCase);

if (autoOpen)
{
    app.Lifetime.ApplicationStarted.Register(() =>
    {
        try
        {
            string launchUrl = app.Urls.FirstOrDefault() ?? configuredUrl;
            Console.WriteLine($"==================================================================");
            Console.WriteLine($"  Online Professional Exams Scheduling & Management System Ready!");
            Console.WriteLine($"  Launching web browser at: {launchUrl}");
            Console.WriteLine($"==================================================================");
            Process.Start(new ProcessStartInfo
            {
                FileName = launchUrl,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Browser Launch Notice] Open manually in your browser: {ex.Message}");
        }
    });
}

app.Run();
