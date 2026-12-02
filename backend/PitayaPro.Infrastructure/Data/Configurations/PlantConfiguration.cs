using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Farms;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class PlantConfiguration : IEntityTypeConfiguration<Plant>
{
    public void Configure(EntityTypeBuilder<Plant> b)
    {
        b.ToTable("plants", t =>
        {
            t.HasCheckConstraint("ck_plants_position", "position_in_row IS NULL OR position_in_row > 0");
        });

        b.HasKey(p => p.PlantId);

        b.Property(p => p.PlantId).HasColumnName("plant_id").ValueGeneratedOnAdd();
        b.Property(p => p.BlockId).HasColumnName("block_id").IsRequired();
        b.Property(p => p.VarietyId).HasColumnName("variety_id");
        b.Property(p => p.PlantingDate).HasColumnName("planting_date");
        b.Property(p => p.Status).HasColumnName("status").HasMaxLength(50).IsRequired().HasDefaultValue("Active");
        b.Property(p => p.Notes).HasColumnName("notes");
        b.Property(p => p.RowId).HasColumnName("row_id");
        b.Property(p => p.PositionInRow).HasColumnName("position_in_row");
        b.Property(p => p.Source).HasColumnName("source").HasMaxLength(100);

        // Ownership chain: user -> farm -> block -> plant. Deleting a block removes its plants.
        b.HasOne(p => p.Block)
            .WithMany()
            .HasForeignKey(p => p.BlockId)
            .OnDelete(DeleteBehavior.Cascade);

        // Varieties are shared reference data: you can't delete one that plants still use.
        b.HasOne(p => p.Variety)
            .WithMany()
            .HasForeignKey(p => p.VarietyId)
            .OnDelete(DeleteBehavior.Restrict);

        // Deleting a row keeps its plants (they just lose their row/position).
        b.HasOne(p => p.Row)
            .WithMany()
            .HasForeignKey(p => p.RowId)
            .OnDelete(DeleteBehavior.SetNull);

        // "Plants in this row, in order." NOT unique yet: waiting for the client to say whether a post can hold several plants.
        b.HasIndex(p => new { p.RowId, p.PositionInRow }).HasDatabaseName("ix_plants_row_id_position");
    }
}
