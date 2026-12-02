using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Farms;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class FarmBlockConfiguration : IEntityTypeConfiguration<FarmBlock>
{
    public void Configure(EntityTypeBuilder<FarmBlock> b)
    {
        b.ToTable("farm_blocks", t =>
        {
            t.HasCheckConstraint("ck_farm_blocks_area", "area IS NULL OR area >= 0");
            t.HasCheckConstraint("ck_farm_blocks_latitude", "latitude IS NULL OR latitude BETWEEN -90 AND 90");
            t.HasCheckConstraint("ck_farm_blocks_longitude", "longitude IS NULL OR longitude BETWEEN -180 AND 180");
            t.HasCheckConstraint("ck_farm_blocks_orientation",
                "orientation_degrees IS NULL OR (orientation_degrees >= 0 AND orientation_degrees < 360)");
        });

        b.HasKey(x => x.BlockId);

        b.Property(x => x.BlockId).HasColumnName("block_id").ValueGeneratedOnAdd();
        b.Property(x => x.FarmId).HasColumnName("farm_id").IsRequired();
        b.Property(x => x.BlockName).HasColumnName("block_name").HasMaxLength(100).IsRequired();
        b.Property(x => x.Area).HasColumnName("area").HasPrecision(10, 2);
        b.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
        b.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
        b.Property(x => x.GrowingSystem).HasColumnName("growing_system").HasMaxLength(100);
        b.Property(x => x.TrellisSystem).HasColumnName("trellis_system").HasMaxLength(100);
        b.Property(x => x.IrrigationSystem).HasColumnName("irrigation_system").HasMaxLength(100);
        b.Property(x => x.SoilType).HasColumnName("soil_type").HasMaxLength(100);
        b.Property(x => x.MulchingType).HasColumnName("mulching_type").HasMaxLength(100);
        b.Property(x => x.Notes).HasColumnName("notes");
        b.Property(x => x.OrientationDegrees).HasColumnName("orientation_degrees").HasPrecision(5, 2);
        b.Property(x => x.BoundaryGeoJson).HasColumnName("boundary_geojson").HasColumnType("jsonb");

        // Block names are unique within a farm (also indexes farm_id for "blocks of this farm").
        b.HasIndex(x => new { x.FarmId, x.BlockName }).IsUnique().HasDatabaseName("ux_farm_blocks_farm_id_block_name");
    }
}
