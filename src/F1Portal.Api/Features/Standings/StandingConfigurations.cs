using F1Portal.Api.Features.Standings.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace F1Portal.Api.Features.Standings;

public class DriverStandingConfiguration : IEntityTypeConfiguration<DriverStanding>
{
    public void Configure(EntityTypeBuilder<DriverStanding> builder)
    {
        builder.HasKey(standing => standing.Id);

        // Half points have been awarded in shortened races, so points are not integral.
        builder.Property(standing => standing.Points).HasPrecision(7, 2);

        builder.HasIndex(standing => new { standing.Season, standing.DriverId }).IsUnique();

        builder.HasOne(standing => standing.Driver)
            .WithMany()
            .HasForeignKey(standing => standing.DriverId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(standing => standing.Constructor)
            .WithMany()
            .HasForeignKey(standing => standing.ConstructorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ConstructorStandingConfiguration : IEntityTypeConfiguration<ConstructorStanding>
{
    public void Configure(EntityTypeBuilder<ConstructorStanding> builder)
    {
        builder.HasKey(standing => standing.Id);

        builder.Property(standing => standing.Points).HasPrecision(7, 2);

        builder.HasIndex(standing => new { standing.Season, standing.ConstructorId }).IsUnique();

        builder.HasOne(standing => standing.Constructor)
            .WithMany()
            .HasForeignKey(standing => standing.ConstructorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
