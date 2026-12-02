using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Farms;
using PitayaPro.Core.Identity;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class FarmConfiguration : IEntityTypeConfiguration<Farm>
{
    public void Configure(EntityTypeBuilder<Farm> b)
    {
        b.ToTable("farms", t =>
        {
            t.HasCheckConstraint("ck_farms_latitude", "latitude IS NULL OR latitude BETWEEN -90 AND 90");
            t.HasCheckConstraint("ck_farms_longitude", "longitude IS NULL OR longitude BETWEEN -180 AND 180");
        });

        b.HasKey(f => f.FarmId);

        b.Property(f => f.FarmId).HasColumnName("farm_id").ValueGeneratedOnAdd();
        b.Property(f => f.UserId).HasColumnName("user_id").IsRequired();
        b.Property(f => f.FarmName).HasColumnName("farm_name").HasMaxLength(200).IsRequired();
        b.Property(f => f.Address).HasColumnName("address");
        b.Property(f => f.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
        b.Property(f => f.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
        b.Property(f => f.Region).HasColumnName("region").HasMaxLength(100);
        b.Property(f => f.ClimateZone).HasColumnName("climate_zone").HasMaxLength(100);
        b.Property(f => f.BoundaryGeoJson).HasColumnName("boundary_geojson").HasColumnType("jsonb");
        b.Property(f => f.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()");

        // One user -> many farms. Deleting a user deletes their farms (and everything below).
        b.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(f => f.UserId)
            .HasPrincipalKey(u => u.Id)
            .OnDelete(DeleteBehavior.Cascade);

        // A user can't have two farms with the same name. Also serves "farms for this user" lookups.
        b.HasIndex(f => new { f.UserId, f.FarmName }).IsUnique().HasDatabaseName("ux_farms_user_id_farm_name");

        b.HasMany(f => f.Blocks)
            .WithOne(x => x.Farm)
            .HasForeignKey(x => x.FarmId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
