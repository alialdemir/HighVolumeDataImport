using HighVolumeDataImport.Domain.Entities;
using HighVolumeDataImport.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HighVolumeDataImport.Infrastructure.Data.Configurations;

public sealed class ImportErrorConfiguration : IEntityTypeConfiguration<ImportError>
{
    public void Configure(EntityTypeBuilder<ImportError> builder)
    {
        builder.ToTable("import_errors");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.ErrorType).HasConversion<int>();
        builder.Property(e => e.ErrorCode).IsRequired().HasMaxLength(64);
        builder.Property(e => e.ErrorMessage).IsRequired().HasMaxLength(1000);
        builder.Property(e => e.RawData).HasMaxLength(4000);

        builder.HasOne<ImportJob>()
            .WithMany()
            .HasForeignKey(e => e.ImportJobId)
            .OnDelete(DeleteBehavior.Cascade);

        // Replaying a batch must not duplicate its diagnostics.
        builder.HasIndex(e => new { e.ImportJobId, e.RowNumber, e.ErrorCode }).IsUnique();
        builder.HasIndex(e => new { e.ImportJobId, e.ErrorType });
    }
}
