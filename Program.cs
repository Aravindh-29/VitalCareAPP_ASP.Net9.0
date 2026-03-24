using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using VitalCare.PatientService.Data;

var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllersWithViews();

// 🔥 Get connection string (NO CRASH)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// 🔥 Register DB ONLY if exists
if (!string.IsNullOrEmpty(connectionString))
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseMySql(
            connectionString,
            new MySqlServerVersion(new Version(8, 0, 0)),
            mysqlOptions =>
            {
                // ✅ Retry (production)
                mysqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null);
            }));
}

// ✅ Health checks
var healthChecks = builder.Services.AddHealthChecks();

if (!string.IsNullOrEmpty(connectionString))
{
    healthChecks.AddDbContextCheck<AppDbContext>("db");
}

var app = builder.Build();


// 🔥 MIGRATION MODE (K8s Job use chestam)
if (args.Contains("--migrate"))
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;

    var logger = services.GetRequiredService<ILogger<Program>>();

    try
    {
        logger.LogInformation("Starting migration...");

        var db = services.GetRequiredService<AppDbContext>();

        var retries = 10;

        while (retries > 0)
        {
            try
            {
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
    }
    catch (Exception ex)
    {
        logger.LogError("Migration failed: {msg}", ex.Message);
        throw;
    }

    return; // 🚨 Important: stop app after migration
}


// 🔥 NORMAL PIPELINE
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// ❌ Avoid HTTPS inside container
// app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Patient}/{action=Index}/{id?}");


// ✅ LIVENESS (app alive ah?)
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});

// ✅ READINESS (DB ready ah?)
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Name == "db"
});

app.Run();