using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Farms;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class VarietyConfiguration : IEntityTypeConfiguration<Variety>
{
    public void Configure(EntityTypeBuilder<Variety> b)
    {
        b.ToTable("varieties", t =>
        {
            t.HasCheckConstraint("ck_varieties_not_own_canonical",
                "canonical_variety_id IS NULL OR canonical_variety_id <> variety_id");
        });

        b.HasKey(v => v.VarietyId);

        b.Property(v => v.VarietyId).HasColumnName("variety_id").ValueGeneratedOnAdd();
        b.Property(v => v.VarietyName).HasColumnName("variety_name").HasMaxLength(150).IsRequired();
        b.Property(v => v.Description).HasColumnName("description");
        b.Property(v => v.CanonicalVarietyId).HasColumnName("canonical_variety_id");
        b.Property(v => v.IsUnidentified).HasColumnName("is_unidentified").IsRequired().HasDefaultValue(false);

        // A spelling variant points at its main variety ("Trish" -> "Tricia"). Deleting the main one just detaches variants.
        b.HasOne<Variety>()
            .WithMany()
            .HasForeignKey(v => v.CanonicalVarietyId)
            .OnDelete(DeleteBehavior.SetNull);
        b.HasIndex(v => v.CanonicalVarietyId).HasDatabaseName("ix_varieties_canonical_variety_id");

        b.HasIndex(v => v.VarietyName).IsUnique().HasDatabaseName("ux_varieties_variety_name");
    }
}
