using EVChargingGrid.Data;
using EVChargingGrid.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// ─── 1. Services & ADO.NET Dependency Injection ──────────────────────────────

builder.Services.AddControllersWithViews();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.Cookie.Name = "EVGrid.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Events.OnRedirectToLogin = ctx =>
        {
            if (ctx.Request.Path.StartsWithSegments("/api"))
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }
            ctx.Response.Redirect(ctx.RedirectUri);
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = ctx =>
        {
            if (ctx.Request.Path.StartsWithSegments("/api"))
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }
            ctx.Response.Redirect(ctx.RedirectUri);
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

// Register ADO.NET Repositories
builder.Services.AddScoped<IStationRepository, StationRepository>();
builder.Services.AddScoped<ISlotRepository, SlotRepository>();
builder.Services.AddScoped<ITransformerRepository, TransformerRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ISystemSettingsRepository, SystemSettingsRepository>();

// Register Domain Services
builder.Services.AddScoped<IAllocationService, AllocationService>();
builder.Services.AddSingleton<ISeedDataService, SeedDataService>();

// ─── 2. Initialize Microsoft SQL Server / LocalDB Database & Tables ───────────

string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection connection string not found.");

try
{
    Console.WriteLine("[Database] Initializing SQL Server / LocalDB database & schema...");
    DatabaseInitializer.Initialize(connectionString);
    Console.WriteLine("[Database] Database initialized and seeded successfully.");
}
catch (Exception ex)
{
    Console.WriteLine($"[Database Warning] Initialization error: {ex.Message}");
}

// ─── 3. Middleware pipeline ───────────────────────────────────────────────────

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// ─── 4. Routing ──────────────────────────────────────────────────────────────

app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
