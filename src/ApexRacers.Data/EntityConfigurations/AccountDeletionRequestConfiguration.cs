using ApexRacers.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ApexRacers.Data.EntityConfigurations;

public class AccountDeletionRequestConfiguration : IEntityTypeConfiguration<AccountDeletionRequest>
{
    /// <summary>The largest Admin reason or stuck cause the table keeps.</summary>
    public const int TextMaxLength = 500;

    public void Configure(EntityTypeBuilder<AccountDeletionRequest> builder)
    {
        // Identity schema beside the account it describes. It cascades with the User row, so a
        // removed account leaves no deletion record behind and its address can register afresh.
        builder.ToTable("AccountDeletionRequests", "identity");
        builder.HasKey(r => r.Id);

        // At most one open request per User; cancelled ones stay as history until the account goes.
        builder.HasIndex(r => r.UserId)
            .IsUnique()
            .HasFilter("\"CancelledAt\" IS NULL")
            .HasDatabaseName("IX_AccountDeletionRequests_UserId_Open");

        // The cleanup pass looks for due requests across every account.
        builder.HasIndex(r => r.DueAt);

        builder.Property(r => r.Source).HasConversion<int>();
        builder.Property(r => r.Reason).HasMaxLength(TextMaxLength);
        builder.Property(r => r.StuckCause).HasMaxLength(TextMaxLength);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
