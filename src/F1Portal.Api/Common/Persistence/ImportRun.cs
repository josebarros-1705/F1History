using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace F1Portal.Api.Common.Persistence;

public enum ImportType
{
    History,
    CurrentSeason,
}

/// <summary>
/// Records each import attempt so the UI can show how fresh the data is, and so a
/// failed import is distinguishable from one that never ran (spec FPL-002, AC-17/18/22/23).
/// </summary>
public class ImportRun
{
    public int Id { get; set; }
    public ImportType ImportType { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public bool Succeeded { get; set; }
    public string? Error { get; set; }
}

public class ImportRunConfiguration : IEntityTypeConfiguration<ImportRun>
{
    public void Configure(EntityTypeBuilder<ImportRun> builder)
    {
        builder.HasKey(run => run.Id);

        builder.Property(run => run.ImportType).HasConversion<string>().HasMaxLength(50);
        builder.Property(run => run.Error).HasMaxLength(2000);

        builder.HasIndex(run => new { run.ImportType, run.Succeeded, run.CompletedAtUtc });
    }
}
