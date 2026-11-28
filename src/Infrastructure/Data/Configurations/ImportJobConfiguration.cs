using HighVolumeDataImport.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HighVolumeDataImport.Infrastructure.Data.Configurations;

public sealed class ImportJobConfiguration : IEntityTypeConfiguration<ImportJob>
{
    public void Configure(EntityTypeBuilder<ImportJob> builder)
    {
        builder.ToTable("import_jobs");
        builder.HasKey(j => j.Id);

        builder.Property(j => j.FileName).IsRequired().HasMaxLength(512);
        builder.Property(j => j.FilePath).IsRequired().HasMaxLength(1024);
        builder.Property(j => j.HangfireJobId).HasMaxLength(128);
        builder.Property(j => j.ErrorMessage).HasMaxLength(4000);
        builder.Property(j => j.Status).HasConversion<int>();
        builder.Property(j => j.Version).IsConcurrencyToken();

        builder.HasIndex(j => j.Status);
        builder.HasIndex(j => j.CreatedAt);
        builder.HasIndex(j => new { j.Status, j.HangfireJobId });
    }
}
