using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.LabTests;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class TestResultConfiguration : IEntityTypeConfiguration<TestResult>
{
    public void Configure(EntityTypeBuilder<TestResult> b)
    {
        b.ToTable("test_results", t =>
        {
            t.HasCheckConstraint("ck_test_results_range", "range_min IS NULL OR range_max IS NULL OR range_min <= range_max");
        });

        b.HasKey(r => r.ResultId);

        b.Property(r => r.ResultId).HasColumnName("result_id").ValueGeneratedOnAdd();
        b.Property(r => r.TestId).HasColumnName("test_id").IsRequired();
        b.Property(r => r.AnalyteCode).HasColumnName("analyte_code").HasMaxLength(20).IsRequired();
        b.Property(r => r.Value).HasColumnName("value").HasPrecision(12, 4).IsRequired();
        b.Property(r => r.Unit).HasColumnName("unit").HasMaxLength(15).IsRequired();
        b.Property(r => r.RangeMin).HasColumnName("range_min").HasPrecision(12, 4);
        b.Property(r => r.RangeMax).HasColumnName("range_max").HasPrecision(12, 4);

        // One row per analyte per test.
        b.HasIndex(r => new { r.TestId, r.AnalyteCode }).IsUnique().HasDatabaseName("ux_test_results_test_id_analyte");
    }
}
