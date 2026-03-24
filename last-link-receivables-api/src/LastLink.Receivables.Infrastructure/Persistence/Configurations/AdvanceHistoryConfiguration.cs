using LastLink.Receivables.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LastLink.Receivables.Infrastructure.Persistence.Configurations;

public class AdvanceHistoryConfiguration : IEntityTypeConfiguration<AdvanceHistory>
{
    public void Configure(EntityTypeBuilder<AdvanceHistory> builder)
    {
        builder.ToTable("advance_histories");

        builder.HasKey(h => h.Id);

        builder.Property(h => h.AdvanceRequestId)
            .IsRequired();

        builder.HasIndex(h => h.AdvanceRequestId);

        builder.Property(h => h.Action)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(h => h.UserId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(h => h.UserType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(h => h.Note)
            .HasMaxLength(500);

        builder.Property(h => h.CreatedAt)
            .IsRequired();

        builder.Property(h => h.UpdatedAt)
            .IsRequired();

        builder.HasOne(h => h.AdvanceRequest)
            .WithMany(a => a.Histories)
            .HasForeignKey(h => h.AdvanceRequestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
