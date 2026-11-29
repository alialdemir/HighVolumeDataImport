using HighVolumeDataImport.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HighVolumeDataImport.Infrastructure.Data.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.CustomerId).IsRequired().HasMaxLength(64);
        builder.Property(c => c.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(c => c.LastName).IsRequired().HasMaxLength(100);
        builder.Property(c => c.NationalId).IsRequired().HasMaxLength(11);
        builder.Property(c => c.DisplayNationalId).IsRequired().HasMaxLength(11);
        builder.Property(c => c.Email).IsRequired().HasMaxLength(256);
        // Masking adds a fixed suffix to the local part, so allow a little more than the raw value.
        builder.Property(c => c.DisplayEmail).IsRequired().HasMaxLength(300);
        builder.Property(c => c.NormalizedEmail).IsRequired().HasMaxLength(256);
        builder.Property(c => c.Phone).HasMaxLength(20);
        builder.Property(c => c.DisplayPhone).HasMaxLength(20);

        // Final database-level guarantee against concurrent duplicate inserts.
        builder.HasIndex(c => c.CustomerId).IsUnique();
        builder.HasIndex(c => c.NationalId).IsUnique();
        builder.HasIndex(c => c.NormalizedEmail).IsUnique();
        builder.HasIndex(c => c.ImportJobId);
        builder.HasIndex(c => c.ImportedAt);
    }
}
