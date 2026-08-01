using F1Portal.Api.Features.Circuits;
using F1Portal.Api.Features.Circuits.Domain;
using F1Portal.Api.Features.Constructors;
using F1Portal.Api.Features.Drivers;
using F1Portal.Api.Features.Drivers.Domain;
using F1Portal.Api.Features.Races;
using F1Portal.Api.Features.Races.Domain;
using F1Portal.Api.Features.Standings;
using F1Portal.Api.Features.Standings.Domain;
using Microsoft.EntityFrameworkCore;

namespace F1Portal.Api.Common.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<Circuit> Circuits => Set<Circuit>();
    public DbSet<Constructor> Constructors => Set<Constructor>();
    public DbSet<Race> Races => Set<Race>();
    public DbSet<RaceWinner> RaceWinners => Set<RaceWinner>();
    public DbSet<DriverStanding> DriverStandings => Set<DriverStanding>();
    public DbSet<ConstructorStanding> ConstructorStandings => Set<ConstructorStanding>();
    public DbSet<ImportRun> ImportRuns => Set<ImportRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
