using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Flowering;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class FruitResultConfiguration : IEntityTypeConfiguration<FruitResult>
{
    public void Configure(EntityTypeBuilder<FruitResult> b)
    {
        b.ToTable("fruit_results", t =>
        {
            t.HasCheckConstraint("ck_fruit_results_counts",
                "(fruit_set_count IS NULL OR fruit_set_count >= 0) " +
                "AND (fruit_aborted_count IS NULL OR fruit_aborted_count >= 0) " +
                "AND (total_harvested IS NULL OR total_harvested >= 0)");
            t.HasCheckConstraint("ck_fruit_results_weights",
                "(total_weight_kg IS NULL OR total_weight_kg >= 0) AND (average_weight_g IS NULL OR average_weight_g >= 0)");
            t.HasCheckConstraint("ck_fruit_results_brix", "brix IS NULL OR brix BETWEEN 0 AND 100");
        });

        b.HasKey(r => r.FruitResultId);

        b.Property(r => r.FruitResultId).HasColumnName("fruit_result_id").ValueGeneratedOnAdd();
        b.Property(r => r.FloweringId).HasColumnName("flowering_id").IsRequired();
        b.Property(r => r.FruitSetCount).HasColumnName("fruit_set_count");
        b.Property(r => r.FruitAbortedCount).HasColumnName("fruit_aborted_count");
        b.Property(r => r.TotalHarvested).HasColumnName("total_harvested");
        b.Property(r => r.TotalWeightKg).HasColumnName("total_weight_kg").HasPrecision(10, 2);
        b.Property(r => r.AverageWeightG).HasColumnName("average_weight_g").HasPrecision(10, 2);
        b.Property(r => r.FruitSize).HasColumnName("fruit_size").HasMaxLength(50);
        b.Property(r => r.FleshColour).HasColumnName("flesh_colour").HasMaxLength(50);
        b.Property(r => r.SkinColour).HasColumnName("skin_colour").HasMaxLength(50);
        b.Property(r => r.Brix).HasColumnName("brix").HasPrecision(5, 2);
        b.Property(r => r.TasteNotes).HasColumnName("taste_notes");
        b.Property(r => r.TextureNotes).HasColumnName("texture_notes");
        b.Property(r => r.ShelfLifeNotes).HasColumnName("shelf_life_notes");
    }
}