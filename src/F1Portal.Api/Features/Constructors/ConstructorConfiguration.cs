using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace F1Portal.Api.Features.Constructors;

public class ConstructorConfiguration : IEntityTypeConfiguration<Constructor>
{
    public void Configure(EntityTypeBuilder<Constructor> builder)
    {
        builder.HasKey(constructor => constructor.Id);

        builder.Property(constructor => constructor.JolpicaConstructorId).HasMaxLength(100).IsRequired();
        builder.HasIndex(constructor => constructor.JolpicaConstructorId).IsUnique();

        builder.Property(constructor => constructor.Name).HasMaxLength(200).IsRequired();
        builder.Property(constructor => constructor.Nationality).HasMaxLength(100);
        builder.Property(constructor => constructor.Colour).HasMaxLength(6);
        builder.Property(constructor => constructor.Url).HasMaxLength(500);
    }
}
