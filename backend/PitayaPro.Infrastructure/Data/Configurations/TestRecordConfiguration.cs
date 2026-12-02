using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.LabTests;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class TestRecordConfiguration : IEntityTypeConfiguration<TestRecord>
{
    public void Configure(EntityTypeBuilder<TestRecord> b)
    {
        b.ToTable("test_records", t =>
        {
            t.HasCheckConstraint("ck_test_records_type", "test_type IN ('SOIL','LEAF')");
            t.HasCheckConstraint("ck_test_records_latitude", "latitude IS NULL OR latitude BETWEEN -90 AND 90");
            t.HasCheckConstraint("ck_test_records_longitude", "longitude IS NULL OR longitude BETWEEN -180 AND 180");
        });

        b.HasKey(r => r.TestId);

        b.Property(r => r.TestId).HasColumnName("test_id").ValueGeneratedOnAdd();
        b.Property(r => r.FarmId).HasColumnName("farm_id").IsRequired();
        b.Property(r => r.BlockId).HasColumnName("block_id");
        b.Property(r => r.RowId).HasColumnName("row_id");
        b.Property(r => r.VarietyId).HasColumnName("variety_id");
        b.Property(r => r.PlantId).HasColumnName("plant_id");
        b.Property(r => r.TestType).HasColumnName("test_type").HasMaxLength(20).IsRequired();
        b.Property(r => r.SampleLabel).HasColumnName("sample_label").HasMaxLength(200);
        b.Property(r => r.PlantPart).HasColumnName("plant_part").HasMaxLength(50);
        b.Property(r => r.LabName).HasColumnName("lab_name").HasMaxLength(200);
        b.Property(r => r.LabFileNo).HasColumnName("lab_file_no").HasMaxLength(50);
        b.Property(r => r.AnalysisPackage).HasColumnName("analysis_package").HasMaxLength(50);
        b.Property(r => r.SampleDate).HasColumnName("sample_date");
        b.Property(r => r.DateReceived).HasColumnName("date_received");
        b.Property(r => r.ResultDate).HasColumnName("result_date");
        b.Property(r => r.CropStage).HasColumnName("crop_stage").HasMaxLength(50);
        b.Property(r => r.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
        b.Property(r => r.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
        b.Property(r => r.ReportUrl).HasColumnName("report_url");
        b.Property(r => r.Notes).HasColumnName("notes");

        b.HasOne(r => r.Farm).WithMany().HasForeignKey(r => r.FarmId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(r => r.Block).WithMany().HasForeignKey(r => r.BlockId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(r => r.Row).WithMany().HasForeignKey(r => r.RowId).OnDelete(DeleteBehavior.SetNull);
        b.HasOne(r => r.Variety).WithMany().HasForeignKey(r => r.VarietyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(r => r.Plant).WithMany().HasForeignKey(r => r.PlantId).OnDelete(DeleteBehavior.SetNull);

        b.HasMany(r => r.Results)
            .WithOne(x => x.Test)
            .HasForeignKey(x => x.TestId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(r => new { r.FarmId, r.SampleDate }).HasDatabaseName("ix_test_records_farm_id_sample_date");
        b.HasIndex(r => r.RowId).HasDatabaseName("ix_test_records_row_id");
    }
}
