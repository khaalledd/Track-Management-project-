using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MusicDistribution.Infrastructure.Persistence;

namespace MusicDistribution.IntegrationTests;

/// <summary>
/// Boots the real application - the real middleware, the real authentication
/// handler, the real authorization policies - against a throwaway SQLite file.
/// <para>
/// A file rather than :memory: because the app opens and closes connections
/// per scope, and an in-memory SQLite database is discarded the moment its
/// last connection closes. A per-factory file keeps the classes isolated from
/// each other without needing connection pinning.
/// </para>
/// </summary>
public class MusicDistributionApiFactory
    : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(
            Path.GetTempPath(),
            $"musicdist-tests-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            // Replace the DbContext registration so tests never touch the
            // database the application normally runs against.
            var descriptor = services.SingleOrDefault(d =>
                d.ServiceType == typeof(DbContextOptions<AppDbContext>));

            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlite($"Data Source={_databasePath}"));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (!disposing)
        {
            return;
        }

        // SQLite keeps the file handle open until the connection pool is
        // cleared, so this has to happen before the delete.
        SqliteConnection.ClearAllPools();

        if (File.Exists(_databasePath))
        {
            File.Delete(_databasePath);
        }
    }
}
