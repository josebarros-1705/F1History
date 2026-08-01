using F1Portal.Api.Features.Races.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace F1Portal.Api.Features.Races;

public class RaceConfiguration : IEntityTypeConfiguration<Race>
{
    public void Configure(EntityTypeBuilder<Race> builder)
    {
        builder.HasKey(race => race.Id);

        builder.Property(race => race.RaceName).HasMaxLength(200).IsRequired();
        builder.Property(race => race.Url).HasMaxLength(500);

        builder.HasIndex(race => new { race.Season, race.Round }).IsUnique();
        builder.HasIndex(race => race.RaceDate);

        builder.HasOne(race => race.Circuit)
            .WithMany()
            .HasForeignKey(race => race.CircuitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(race => race.Winner)
            .WithOne(winner => winner.Race)
            .HasForeignKey<RaceWinner>(winner => winner.RaceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RaceWinnerConfiguration : IEntityTypeConfiguration<RaceWinner>
{
    public void Configure(EntityTypeBuilder<RaceWinner> builder)
    {
        builder.HasKey(winner => winner.RaceId);

        builder.Property(winner => winner.Status).HasMaxLength(100);

        builder.HasOne(winner => winner.Driver)
            .WithMany()
            .HasForeignKey(winner => winner.DriverId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(winner => winner.Constructor)
            .WithMany()
            .HasForeignKey(winner => winner.ConstructorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
