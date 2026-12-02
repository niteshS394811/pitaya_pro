using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.PestsDisease;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class PestObservationConfiguration : IEntityTypeConfiguration<PestObservation>
{
    public void Configure(EntityTypeBuilder<PestObservation> b)
    {
        b.ToTable("pest_observations", t =>
        {
            // The client's three levels.
            t.HasCheckConstraint("ck_pest_observations_severity", "severity IN ('Present','Concern','Infestation')");
        });

        b.HasKey(o => o.PestObservationId);

        b.Property(o => o.PestObservationId).HasColumnName("pest_observation_id").ValueGeneratedOnAdd();
        b.Property(o => o.BlockId).HasColumnName("block_id").IsRequired();
        b.Property(o => o.RowId).HasColumnName("row_id");
        b.Property(o => o.PlantId).HasColumnName("plant_id");
        b.Property(o => o.ObservationDate).HasColumnName("observation_date").IsRequired();
        b.Property(o => o.PestName).HasColumnName("pest_name").HasMaxLength(100).IsRequired();
        b.Property(o => o.Severity).HasColumnName("severity").HasMaxLength(20).IsRequired();
        b.Property(o => o.Treatment).HasColumnName("treatment");
        b.Property(o => o.TreatmentDate).HasColumnName("treatment_date");
        b.Property(o => o.Notes).HasColumnName("notes");
        b.Property(o => o.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()");

        b.HasOne(o => o.Block).WithMany().HasForeignKey(o => o.BlockId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(o => o.Row).WithMany().HasForeignKey(o => o.RowId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(o => o.Plant).WithMany().HasForeignKey(o => o.PlantId).OnDelete(DeleteBehavior.SetNull);

        b.HasIndex(o => new { o.BlockId, o.ObservationDate }).HasDatabaseName("ix_pest_observations_block_id_observation_date");
        b.HasIndex(o => o.RowId).HasDatabaseName("ix_pest_observations_row_id");
        b.HasIndex(o => o.PlantId).HasDatabaseName("ix_pest_observations_plant_id");
    }
}
