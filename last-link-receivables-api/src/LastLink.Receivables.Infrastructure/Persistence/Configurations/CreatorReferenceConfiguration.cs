using LastLink.Receivables.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LastLink.Receivables.Infrastructure.Persistence.Configurations;

public class CreatorReferenceConfiguration : IEntityTypeConfiguration<CreatorReference>
{
    public void Configure(EntityTypeBuilder<CreatorReference> builder)
    {
        builder.ToTable("creator_references");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(c => c.AdvanceFeePercentage)
            .HasPrecision(5, 2);

        builder.Property(c => c.SaleFeePercentage)
            .HasPrecision(5, 2);

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .IsRequired();

        builder.HasOne(c => c.Balance)
            .WithOne(b => b.Creator)
            .HasForeignKey<CreatorBalance>(b => b.CreatorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
