using LastLink.Receivables.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LastLink.Receivables.Infrastructure.Persistence.Configurations;

public class AdvanceRequestConfiguration : IEntityTypeConfiguration<AdvanceRequest>
{
    public void Configure(EntityTypeBuilder<AdvanceRequest> builder)
    {
        builder.ToTable("advance_requests");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.CreatorId)
            .IsRequired();

        builder.HasIndex(a => a.CreatorId);

        builder.HasIndex(a => a.Status);

        builder.Property(a => a.GrossAmount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(a => a.FeePercentage)
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(a => a.FeeAmount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(a => a.NetAmount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(a => a.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(a => a.RejectionReason)
            .HasMaxLength(500);

        builder.Property(a => a.ReleasedAt);

        builder.Property(a => a.CancellationReason)
            .HasMaxLength(50);

        builder.Property(a => a.CreatedAt)
            .IsRequired();

        builder.Property(a => a.UpdatedAt)
            .IsRequired();

        builder.HasOne(a => a.Creator)
            .WithMany(c => c.AdvanceRequests)
            .HasForeignKey(a => a.CreatorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
