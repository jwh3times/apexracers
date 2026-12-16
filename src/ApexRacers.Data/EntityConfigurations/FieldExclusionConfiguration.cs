using ApexRacers.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApexRacers.Data.EntityConfigurations;

public class FieldExclusionConfiguration : IEntityTypeConfiguration<FieldExclusion>
{
    /// <summary>The longest note or lift evidence the table keeps.</summary>
    public const int TextMaxLength = 500;

    public void Configure(EntityTypeBuilder<FieldExclusion> builder)
    {
        builder.ToTable("FieldExclusions");
        builder.HasKey(e => e.Id);

        // At most one active exclusion per Customer ID. The race-results query filter looks
        // exclusions up by this index on every Field read.
        builder.HasIndex(e => e.CustomerId)
            .IsUnique()
            .HasFilter("\"LiftedAt\" IS NULL")
            .HasDatabaseName("IX_FieldExclusions_CustomerId_Active");

        builder.Property(e => e.Note).HasMaxLength(TextMaxLength).IsRequired();
        builder.Property(e => e.LiftEvidence).HasMaxLength(TextMaxLength);
    }
}
