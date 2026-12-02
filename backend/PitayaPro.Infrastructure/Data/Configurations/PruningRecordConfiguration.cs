using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Inputs;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class PruningRecordConfiguration : IEntityTypeConfiguration<PruningRecord>
{
    public void Configure(EntityTypeBuilder<PruningRecord> b)
    {
        b.ToTable("pruning_records", t =>
        {
            t.HasCheckConstraint("ck_pruning_records_amount", "amount_removed_kg IS NULL OR amount_removed_kg >= 0");
        });

        b.HasKey(p => p.PruningId);

        b.Property(p => p.PruningId).HasColumnName("pruning_id").ValueGeneratedOnAdd();
        b.Property(p => p.PlantId).HasColumnName("plant_id");
        b.Property(p => p.BlockId).HasColumnName("block_id");
        b.Property(p => p.PruningDate).HasColumnName("pruning_date").IsRequired();
        b.Property(p => p.PruningType).HasColumnName("pruning_type").HasMaxLength(50);
        b.Property(p => p.AmountRemovedKg).HasColumnName("amount_removed_kg").HasPrecision(10, 2);
        b.Property(p => p.WasteMethod).HasColumnName("waste_method").HasMaxLength(50);
        b.Property(p => p.Reason).HasColumnName("reason").HasMaxLength(200);
        b.Property(p => p.RegrowthObservation).HasColumnName("regrowth_observation");
        b.Property(p => p.FloweringResponse).HasColumnName("flowering_response");
        b.Property(p => p.Notes).HasColumnName("notes");

        b.HasOne(p => p.Plant).WithMany().HasForeignKey(p => p.PlantId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(p => p.Block).WithMany().HasForeignKey(p => p.BlockId).OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(p => new { p.BlockId, p.PruningDate }).HasDatabaseName("ix_pruning_records_block_id_date");
    }
}
