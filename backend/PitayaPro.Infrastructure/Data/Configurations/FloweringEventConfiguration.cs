using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Flowering;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class FloweringEventConfiguration : IEntityTypeConfiguration<FloweringEvent>
{
    public void Configure(EntityTypeBuilder<FloweringEvent> b)
    {
        b.ToTable("flowering_events", t =>
        {
            // Dates must be in lifecycle order whenever both are present.
            t.HasCheckConstraint("ck_flowering_events_bud_before_flower",
                "budding_date IS NULL OR flowering_date IS NULL OR flowering_date >= budding_date");
            t.HasCheckConstraint("ck_flowering_events_flower_before_pick",
                "flowering_date IS NULL OR fruit_picking_date IS NULL OR fruit_picking_date >= flowering_date");
        });

        b.HasKey(e => e.FloweringId);

        b.Property(e => e.FloweringId).HasColumnName("flowering_id").ValueGeneratedOnAdd();
        b.Property(e => e.PlantId).HasColumnName("plant_id").IsRequired();
        b.Property(e => e.VarietyId).HasColumnName("variety_id");
        b.Property(e => e.BlockId).HasColumnName("block_id");
        b.Property(e => e.BuddingDate).HasColumnName("budding_date");
        b.Property(e => e.FloweringDate).HasColumnName("flowering_date");
        b.Property(e => e.PollinationDate).HasColumnName("pollination_date");
        b.Property(e => e.FruitPickingDate).HasColumnName("fruit_picking_date");
        b.Property(e => e.PollinationMethod)
            .HasColumnName("pollination_method")
            .HasMaxLength(50)
            .HasConversion<string>();
        b.Property(e => e.PollenVarietyId).HasColumnName("pollen_variety_id");
        b.Property(e => e.WeatherNotes).HasColumnName("weather_notes");
        b.Property(e => e.Notes).HasColumnName("notes");
        b.Property(e => e.MoonPhase).HasColumnName("moon_phase").HasMaxLength(30);
        b.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()");

        b.HasOne(e => e.Plant)
            .WithMany()
            .HasForeignKey(e => e.PlantId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasOne(e => e.Variety)
            .WithMany()
            .HasForeignKey(e => e.VarietyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(e => e.PollenVariety)
            .WithMany()
            .HasForeignKey(e => e.PollenVarietyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(e => e.Block)
            .WithMany()
            .HasForeignKey(e => e.BlockId)
            .OnDelete(DeleteBehavior.SetNull);

        b.HasMany(e => e.FruitResults)
            .WithOne(r => r.FloweringEvent)
            .HasForeignKey(r => r.FloweringId)
            .OnDelete(DeleteBehavior.Cascade);

        // "Flowering history of this plant, newest first."
        b.HasIndex(e => new { e.PlantId, e.FloweringDate }).HasDatabaseName("ix_flowering_events_plant_id_flowering_date");
    }
}