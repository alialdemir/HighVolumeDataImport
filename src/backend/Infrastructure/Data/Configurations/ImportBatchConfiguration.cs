using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HighVolumeDataImport.Infrastructure.Data.Configurations;

public sealed class ImportBatchConfiguration : IEntityTypeConfiguration<ImportBatch>
{
    public void Configure(EntityTypeBuilder<ImportBatch> builder)
    {
        builder.ToTable("import_batches");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Status).HasConversion<int>().HasDefaultValue(ImportBatchStatus.Pending);

        builder.HasOne<ImportJob>()
            .WithMany()
            .HasForeignKey(b => b.ImportJobId)
            .OnDelete(DeleteBehavior.Cascade);

        // Idempotency: a retried batch number can never be written twice.
        builder.HasIndex(b => new { b.ImportJobId, b.BatchNumber }).IsUnique();
        builder.HasIndex(b => new { b.ImportJobId, b.Status });
    }
}
