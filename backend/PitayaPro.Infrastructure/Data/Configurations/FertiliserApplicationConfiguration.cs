using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Inputs;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class FertiliserApplicationConfiguration : IEntityTypeConfiguration<FertiliserApplication>
{
    public void Configure(EntityTypeBuilder<FertiliserApplication> b)
    {
        b.ToTable("fertiliser_applications", t =>
        {
            t.HasCheckConstraint("ck_fertiliser_applications_rate", "application_rate IS NULL OR application_rate >= 0");
        });

        b.HasKey(a => a.ApplicationId);

        b.Property(a => a.ApplicationId).HasColumnName("application_id").ValueGeneratedOnAdd();
        b.Property(a => a.FarmId).HasColumnName("farm_id").IsRequired();
        b.Property(a => a.BlockId).HasColumnName("block_id");
        b.Property(a => a.ProductId).HasColumnName("product_id");
        b.Property(a => a.ApplicationDate).HasColumnName("application_date").IsRequired();
        b.Property(a => a.ApplicationRate).HasColumnName("application_rate").HasPrecision(10, 3);
        b.Property(a => a.RateUnit).HasColumnName("rate_unit").HasMaxLength(30);
        b.Property(a => a.ApplicationMethod).HasColumnName("application_method").HasMaxLength(50);
        b.Property(a => a.Purpose).HasColumnName("purpose").HasMaxLength(100);
        b.Property(a => a.Notes).HasColumnName("notes");
        b.Property(a => a.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");

        b.HasOne(a => a.Farm).WithMany().HasForeignKey(a => a.FarmId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(a => a.Block).WithMany().HasForeignKey(a => a.BlockId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(a => a.Product).WithMany().HasForeignKey(a => a.ProductId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(a => new { a.FarmId, a.ApplicationDate }).HasDatabaseName("ix_fertiliser_applications_farm_id_date");
    }
}
