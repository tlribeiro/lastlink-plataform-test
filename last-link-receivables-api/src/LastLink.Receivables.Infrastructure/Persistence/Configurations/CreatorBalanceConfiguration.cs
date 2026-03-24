using LastLink.Receivables.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LastLink.Receivables.Infrastructure.Persistence.Configurations;

public class CreatorBalanceConfiguration : IEntityTypeConfiguration<CreatorBalance>
{
    public void Configure(EntityTypeBuilder<CreatorBalance> builder)
    {
        builder.ToTable("creator_balances");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.CreatorId)
            .IsRequired();

        builder.HasIndex(b => b.CreatorId)
            .IsUnique();

        builder.Property(b => b.AvailableBalance)
            .HasPrecision(18, 2)
            .HasDefaultValue(0m);

        builder.Property(b => b.PendingBalance)
            .HasPrecision(18, 2)
            .HasDefaultValue(0m);

        builder.Property(b => b.BlockedBalance)
            .HasPrecision(18, 2)
            .HasDefaultValue(0m);

        builder.Ignore(b => b.TotalBalance);

        builder.Property(b => b.Currency)
            .IsRequired()
            .HasMaxLength(3)
            .HasDefaultValue("BRL");

        builder.Property(b => b.Version)
            .IsRowVersion();

        builder.Property(b => b.CreatedAt)
            .IsRequired();

        builder.Property(b => b.UpdatedAt)
            .IsRequired();
    }
}
