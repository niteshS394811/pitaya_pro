using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Farms;
using PitayaPro.Core.Identity;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class WeatherRemarkConfiguration : IEntityTypeConfiguration<WeatherRemark>
{
    public void Configure(EntityTypeBuilder<WeatherRemark> b)
    {
        b.ToTable("weather_remarks", t =>
        {
            t.HasCheckConstraint("ck_weather_remarks_severity",
                "severity IS NULL OR severity IN ('Light','Moderate','Severe')");
        });

        b.HasKey(r => r.RemarkId);

        b.Property(r => r.RemarkId).HasColumnName("remark_id").ValueGeneratedOnAdd();
        b.Property(r => r.FarmId).HasColumnName("farm_id").IsRequired();
        b.Property(r => r.BlockId).HasColumnName("block_id");
        b.Property(r => r.RemarkDate).HasColumnName("remark_date").IsRequired();
        b.Property(r => r.WeatherRecordId).HasColumnName("weather_record_id");
        b.Property(r => r.EventType).HasColumnName("event_type").HasMaxLength(50).IsRequired();
        b.Property(r => r.Severity).HasColumnName("severity").HasMaxLength(20);
        b.Property(r => r.Remark).HasColumnName("remark").IsRequired();
        b.Property(r => r.CreatedBy).HasColumnName("created_by").IsRequired();
        b.Property(r => r.CreatedAt).HasColumnName("created_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        b.Property(r => r.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamp with time zone").HasDefaultValueSql("now()");
        b.Property(r => r.DeletedAt).HasColumnName("deleted_at").HasColumnType("timestamp with time zone");

        b.HasOne(r => r.Farm).WithMany().HasForeignKey(r => r.FarmId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(r => r.Block).WithMany().HasForeignKey(r => r.BlockId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(r => r.WeatherRecord).WithMany().HasForeignKey(r => r.WeatherRecordId).OnDelete(DeleteBehavior.SetNull);

        // NoAction (checked after cascades): a user who wrote remarks cannot be removed on its own,
        // but deleting a user still removes their farms and everything under them.
        b.HasOne(r => r.Author).WithMany().HasForeignKey(r => r.CreatedBy).OnDelete(DeleteBehavior.NoAction);

        b.HasIndex(r => new { r.FarmId, r.RemarkDate }).HasDatabaseName("ix_weather_remarks_farm_id_remark_date");
        b.HasIndex(r => r.BlockId).HasDatabaseName("ix_weather_remarks_block_id");
    }
}
