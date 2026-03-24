using LastLink.Receivables.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LastLink.Receivables.Infrastructure.Persistence.Configurations;

public class BalanceTransactionConfiguration : IEntityTypeConfiguration<BalanceTransaction>
{
    public void Configure(EntityTypeBuilder<BalanceTransaction> builder)
    {
        builder.ToTable("balance_transactions");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.CreatorId)
            .IsRequired();

        builder.HasIndex(t => t.CreatorId);

        builder.HasIndex(t => t.CreatedAt);

        builder.Property(t => t.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(t => t.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(t => t.FeePercentage)
            .HasPrecision(5, 2);

        builder.Property(t => t.FeeAmount)
            .HasPrecision(18, 2);

        builder.Property(t => t.NetAmount)
            .HasPrecision(18, 2);

        builder.Property(t => t.Description)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(t => t.ReferenceType)
            .HasMaxLength(50);

        builder.Property(t => t.ReferenceId)
            .HasMaxLength(100);

        builder.Property(t => t.CreatedAt)
            .IsRequired();

        builder.Property(t => t.UpdatedAt)
            .IsRequired();

        builder.HasOne(t => t.Creator)
            .WithMany(c => c.Transactions)
            .HasForeignKey(t => t.CreatorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
