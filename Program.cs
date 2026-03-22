using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using VitalCare.PatientService.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Connection string (ENV > appsettings)
var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string not found");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(
        connectionString,
        new MySqlServerVersion(new Version(8, 0, 0)),
        mysqlOptions =>
        {
            mysqlOptions.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null);
        }));

// ✅ Health checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("db");

var app = builder.Build();


// 🔥 ✅ CONDITIONAL MIGRATION (KEY FOR SCALING)
if (args.Contains("--migrate"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    var retries = 10;

    while (retries > 0)
    {
        try
        {
            logger.LogInformation("Running migrations... Attempts left: {retries}", retries);

            db.Database.Migrate();

            logger.LogInformation("Migration completed.");
            break;
        }
        catch (Exception ex)
        {
            retries--;
            logger.LogWarning("DB not ready: {msg}", ex.Message);

            if (retries == 0)
                throw;

            Thread.Sleep(5000);
        }
    }

    return; // 🚨 Exit after migration (important)
}


// Normal app pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// ❌ No HTTPS in container
// app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Patient}/{action=Index}/{id?}");


// ✅ Liveness
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

// ✅ Readiness (DB must be ready)
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Name == "db"
});

app.Run();