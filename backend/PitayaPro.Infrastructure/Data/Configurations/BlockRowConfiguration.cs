using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Farms;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class BlockRowConfiguration : IEntityTypeConfiguration<BlockRow>
{
    public void Configure(EntityTypeBuilder<BlockRow> b)
    {
        b.ToTable("block_rows", t =>
        {
            t.HasCheckConstraint("ck_block_rows_orientation",
                "orientation_degrees IS NULL OR (orientation_degrees >= 0 AND orientation_degrees < 360)");
            t.HasCheckConstraint("ck_block_rows_sizes",
                "(length_m IS NULL OR length_m >= 0) AND (post_spacing_m IS NULL OR post_spacing_m >= 0) AND (row_spacing_m IS NULL OR row_spacing_m >= 0)");
            t.HasCheckConstraint("ck_block_rows_support_type", "support_type IN ('SinglePost','Trellis')");
            // A row line needs both ends: all four coordinates or none.
            t.HasCheckConstraint("ck_block_rows_line",
                "(start_latitude IS NULL AND start_longitude IS NULL AND end_latitude IS NULL AND end_longitude IS NULL) OR " +
                "(start_latitude BETWEEN -90 AND 90 AND end_latitude BETWEEN -90 AND 90 AND " +
                "start_longitude BETWEEN -180 AND 180 AND end_longitude BETWEEN -180 AND 180)");
        });

        b.HasKey(r => r.RowId);

        b.Property(r => r.RowId).HasColumnName("row_id").ValueGeneratedOnAdd();
        b.Property(r => r.BlockId).HasColumnName("block_id").IsRequired();
        b.Property(r => r.RowLabel).HasColumnName("row_label").HasMaxLength(100).IsRequired();
        b.Property(r => r.SortOrder).HasColumnName("sort_order").IsRequired().HasDefaultValue(0);
        b.Property(r => r.OrientationDegrees).HasColumnName("orientation_degrees").HasPrecision(5, 2);
        b.Property(r => r.LengthM).HasColumnName("length_m").HasPrecision(8, 2);
        b.Property(r => r.PostSpacingM).HasColumnName("post_spacing_m").HasPrecision(6, 2);
        b.Property(r => r.RowSpacingM).HasColumnName("row_spacing_m").HasPrecision(6, 2);
        b.Property(r => r.Notes).HasColumnName("notes");
        b.Property(r => r.SupportType).HasColumnName("support_type").HasMaxLength(20).IsRequired()
            .HasDefaultValue(RowSupportTypes.SinglePost);
        b.Property(r => r.StartLatitude).HasColumnName("start_latitude").HasPrecision(9, 6);
        b.Property(r => r.StartLongitude).HasColumnName("start_longitude").HasPrecision(9, 6);
        b.Property(r => r.EndLatitude).HasColumnName("end_latitude").HasPrecision(9, 6);
        b.Property(r => r.EndLongitude).HasColumnName("end_longitude").HasPrecision(9, 6);

        b.HasOne(r => r.Block)
            .WithMany()
            .HasForeignKey(r => r.BlockId)
            .OnDelete(DeleteBehavior.Cascade);

        // "Row 1" exists in several blocks, so labels are unique only inside one block.
        b.HasIndex(r => new { r.BlockId, r.RowLabel }).IsUnique().HasDatabaseName("ux_block_rows_block_id_row_label");
    }
}
