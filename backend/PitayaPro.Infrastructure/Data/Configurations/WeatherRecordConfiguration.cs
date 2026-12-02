using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Farms;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class WeatherRecordConfiguration : IEntityTypeConfiguration<WeatherRecord>
{
    public void Configure(EntityTypeBuilder<WeatherRecord> b)
    {
        b.ToTable("weather_records", t =>
        {
            t.HasCheckConstraint("ck_weather_records_humidity", "humidity IS NULL OR humidity BETWEEN 0 AND 100");
            t.HasCheckConstraint("ck_weather_records_rainfall", "rainfall_mm IS NULL OR rainfall_mm >= 0");
            t.HasCheckConstraint("ck_weather_records_temp_range",
                "temperature_min IS NULL OR temperature_max IS NULL OR temperature_min <= temperature_max");
            t.HasCheckConstraint("ck_weather_records_record_type", "record_type IN ('Observed','Forecast')");
        });

        b.HasKey(w => w.WeatherId);

        b.Property(w => w.WeatherId).HasColumnName("weather_id").ValueGeneratedOnAdd();
        b.Property(w => w.FarmId).HasColumnName("farm_id").IsRequired();
        b.Property(w => w.RecordDate).HasColumnName("record_date").IsRequired();
        b.Property(w => w.TemperatureMin).HasColumnName("temperature_min").HasPrecision(5, 2);
        b.Property(w => w.TemperatureMax).HasColumnName("temperature_max").HasPrecision(5, 2);
        b.Property(w => w.RainfallMm).HasColumnName("rainfall_mm").HasPrecision(8, 2);
        b.Property(w => w.Humidity).HasColumnName("humidity").HasPrecision(5, 2);
        b.Property(w => w.Source).HasColumnName("source").HasMaxLength(100);
        b.Property(w => w.RecordType).HasColumnName("record_type").HasMaxLength(20).IsRequired().HasDefaultValue("Observed");
        b.Property(w => w.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()");

        b.HasOne(w => w.Farm)
            .WithMany()
            .HasForeignKey(w => w.FarmId)
            .OnDelete(DeleteBehavior.Cascade);

        // One observed and one forecast record per farm per day. This is what makes Hangfire re-runs and
        // offline-sync retries idempotent (upsert on this key) and serves "weather for farm X between dates".
        b.HasIndex(w => new { w.FarmId, w.RecordDate, w.RecordType }).IsUnique().HasDatabaseName("ux_weather_records_farm_id_record_date_type");
    }
}