using F1Portal.Api.Common.Persistence;
using F1Portal.Api.Features.DataImport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;

namespace F1Portal.Tests.Fixtures;

public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }

    /// <summary>
    /// Truncates every table in one statement. CASCADE is required because these tables
    /// are linked by foreign keys; listing them together avoids ordering concerns and
    /// keeps this correct as new tables are added.
    /// </summary>
    public async Task ResetDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlRawAsync(
            """
            TRUNCATE TABLE
                "Drivers", "Circuits", "Constructors", "Races", "RaceWinners",
                "DriverStandings", "ConstructorStandings", "ImportRuns"
            RESTART IDENTITY CASCADE
            """);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // The import scheduler is a hosted service: left enabled it would start with every
        // test host and call the live Jolpica API. Tests seed their own data instead.
        builder.UseSetting($"{ImportSchedulerOptions.SectionName}:Enabled", "false");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseNpgsql(_postgres.GetConnectionString()));
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await base.DisposeAsync();
    }
}
