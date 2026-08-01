using F1Portal.Api.Features.Circuits.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace F1Portal.Api.Features.Circuits;

public class CircuitConfiguration : IEntityTypeConfiguration<Circuit>
{
    public void Configure(EntityTypeBuilder<Circuit> builder)
    {
        builder.HasKey(circuit => circuit.Id);

        builder.Property(circuit => circuit.JolpicaCircuitId).HasMaxLength(100).IsRequired();
        builder.HasIndex(circuit => circuit.JolpicaCircuitId).IsUnique();

        builder.Property(circuit => circuit.Name).HasMaxLength(200).IsRequired();
        builder.Property(circuit => circuit.Locality).HasMaxLength(200);
        builder.Property(circuit => circuit.Country).HasMaxLength(100);
        builder.Property(circuit => circuit.Url).HasMaxLength(500);
        builder.Property(circuit => circuit.TrackViewBox).HasMaxLength(100);
    }
}
