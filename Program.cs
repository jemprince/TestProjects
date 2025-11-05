using Microsoft.EntityFrameworkCore;
using MyProject.Data;
using MyProject;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Use MySQL for all environments (Development, Staging, Production) per user preference.
// The connection string is read from Configuration: ConnectionStrings:DefaultConnection
// Example default in appsettings.json: "Server=127.0.0.1;Port=3306;Database=MyProjectDb;User=root;Password=YourStrongPass123;"
var defaultConn = builder.Configuration.GetConnectionString("DefaultConnection")
                  ?? "Server=127.0.0.1;Port=3306;Database=MyProjectDb;User=root;Password=YourStrongPass123;";

// Try to use Pomelo MySQL provider with auto-detected server version. If the
// MySQL server is unreachable during local development, fall back to a
// local SQLite file so the app remains runnable without requiring Docker.
try
{
    var serverVersion = ServerVersion.AutoDetect(defaultConn);
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseMySql(defaultConn, serverVersion));
}
catch (Exception ex)
{
    // Only fallback automatically in Development — in Production we should fail fast
    // so the deployment can be fixed.
    if (builder.Environment.IsDevelopment())
    {
        var sqliteConn = builder.Configuration.GetConnectionString("SqliteConnection") ?? "Data Source=dev.db";
        builder.Services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite(sqliteConn));

        // Log a warning at startup that we fell back to SQLite.
        builder.Logging.AddFilter("FallbackToSqlite", LogLevel.Warning);
        var logger = LoggerFactory.Create(lb => lb.AddConsole()).CreateLogger("FallbackToSqlite");
        logger.LogWarning(ex, "Could not connect to MySQL at startup; falling back to SQLite (dev.db).");
    }
    else
    {
        throw;
    }
}

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

builder.Services.AddHttpClient("api", client =>
{
    client.BaseAddress = new Uri("http://localhost:5192"); 
});

var app = builder.Build();
// Apply any pending EF Core migrations on startup. This ensures the database
// is created and schema is up-to-date when the app first runs. Failures are
// logged but don't crash the host so the admin can inspect the problem.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        // For Development with SQLite, we'll drop and recreate the database when the model changes
        // This ensures we don't have migration issues with the SQLite fallback database
        try
        {
            if (app.Environment.IsDevelopment())
            {
                // In development, if there's a problem, just recreate the database
                try
                {
                    db.Database.Migrate();
                }
                catch (Exception ex)
                {
                    app.Logger.LogWarning(ex, "Migration failed, recreating database...");
                    db.Database.EnsureDeleted();
                    db.Database.Migrate();
                }
            }
            else
            {
                // In production, always use migrations
                if (!db.Database.GetPendingMigrations().Any())
                {
                    app.Logger.LogInformation("Database is up to date.");
                }
                else
                {
                    app.Logger.LogInformation("Applying pending migrations...");
                    db.Database.Migrate();
                    app.Logger.LogInformation("Migrations applied successfully.");
                }
            }
        }
        catch (Exception ex)
        {
            if (app.Environment.IsDevelopment())
            {
                // Final fallback for development - if all else fails, use SQLite
                app.Logger.LogWarning(ex, "Database operations failed, falling back to SQLite...");
                if (db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
                {
                    db.Database.EnsureDeleted();
                    db.Database.EnsureCreated();
                }
                else throw;
            }
            else throw;
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetService<ILogger<Program>>();
        logger?.LogError(ex, "An error occurred while migrating or initializing the database.");
    }
}

// If the application was launched with the --migrate flag, we've already
// applied migrations in the block above; exit now so the container entrypoint
// can proceed (or the one-off migrate run can finish quickly).
if (args != null && args.Contains("--migrate"))
{
    Console.WriteLine("--migrate flag detected: migrations applied (if any). Exiting.");
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.MapControllers();
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
