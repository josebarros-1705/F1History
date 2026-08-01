using F1Portal.Api.Features.Drivers.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace F1Portal.Api.Features.Drivers;

public class DriverConfiguration : IEntityTypeConfiguration<Driver>
{
    public void Configure(EntityTypeBuilder<Driver> builder)
    {
        builder.HasKey(driver => driver.Id);

        builder.Property(driver => driver.JolpicaDriverId).HasMaxLength(100).IsRequired();
        builder.HasIndex(driver => driver.JolpicaDriverId).IsUnique();

        builder.Property(driver => driver.Code).HasMaxLength(10);
        builder.Property(driver => driver.Url).HasMaxLength(500);
        builder.Property(driver => driver.PhotoUrl).HasMaxLength(500);
        builder.Property(driver => driver.GivenName).HasMaxLength(200).IsRequired();
        builder.Property(driver => driver.FamilyName).HasMaxLength(200).IsRequired();
        builder.Property(driver => driver.Nationality).HasMaxLength(100);
    }
}
