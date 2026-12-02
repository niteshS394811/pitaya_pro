using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Farms;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class PlantObservationConfiguration : IEntityTypeConfiguration<PlantObservation>
{
    public void Configure(EntityTypeBuilder<PlantObservation> b)
    {
        b.ToTable("plant_observations", t =>
        {
            // Same closed lists as the professor's spreadsheet dropdowns.
            t.HasCheckConstraint("ck_plant_observations_stage",
                "stage IS NULL OR stage IN ('Bud','Flower','Fruit','Harvested','None')");
            t.HasCheckConstraint("ck_plant_observations_growth",
                "growth IS NULL OR growth IN ('Min','Normal','Excessive')");
            t.HasCheckConstraint("ck_plant_observations_counts",
                "(bud_count IS NULL OR bud_count >= 0) AND (flower_count IS NULL OR flower_count >= 0) AND (fruit_count IS NULL OR fruit_count >= 0)");
        });

        b.HasKey(o => o.ObservationId);

        b.Property(o => o.ObservationId).HasColumnName("observation_id").ValueGeneratedOnAdd();
        b.Property(o => o.BlockId).HasColumnName("block_id").IsRequired();
        b.Property(o => o.VarietyId).HasColumnName("variety_id");
        b.Property(o => o.PlantId).HasColumnName("plant_id");
        b.Property(o => o.ObservationDate).HasColumnName("observation_date").IsRequired();
        b.Property(o => o.Stage).HasColumnName("stage").HasMaxLength(50).HasConversion<string>();
        b.Property(o => o.Growth).HasColumnName("growth").HasMaxLength(50).HasConversion<string>();
        b.Property(o => o.BudCount).HasColumnName("bud_count");
        b.Property(o => o.FlowerCount).HasColumnName("flower_count");
        b.Property(o => o.FruitCount).HasColumnName("fruit_count");
        b.Property(o => o.Notes).HasColumnName("notes");
        b.Property(o => o.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()");

        b.HasOne(o => o.Block).WithMany().HasForeignKey(o => o.BlockId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(o => o.Variety).WithMany().HasForeignKey(o => o.VarietyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(o => o.Plant).WithMany().HasForeignKey(o => o.PlantId).OnDelete(DeleteBehavior.SetNull);

        // "Latest observations for this location", the tracker's Summary view.
        b.HasIndex(o => new { o.BlockId, o.ObservationDate }).HasDatabaseName("ix_plant_observations_block_id_observation_date");
    }
}
