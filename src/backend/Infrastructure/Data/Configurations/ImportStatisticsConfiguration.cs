using HighVolumeDataImport.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HighVolumeDataImport.Infrastructure.Data.Configurations;

public sealed class ImportStatisticsConfiguration : IEntityTypeConfiguration<ImportStatistics>
{
    public void Configure(EntityTypeBuilder<ImportStatistics> builder)
    {
        builder.ToTable("import_statistics");
        builder.HasKey(s => s.UserId);
        builder.Property(s => s.UserId).IsRequired().HasMaxLength(64);
        builder.Property(s => s.UpdatedAt).IsRequired();
    }
}
