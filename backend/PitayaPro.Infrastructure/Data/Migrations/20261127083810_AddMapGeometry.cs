using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PitayaPro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMapGeometry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "boundary_geojson",
                table: "farms",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "boundary_geojson",
                table: "farm_blocks",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "end_latitude",
                table: "block_rows",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "end_longitude",
                table: "block_rows",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "start_latitude",
                table: "block_rows",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "start_longitude",
                table: "block_rows",
                type: "numeric(9,6)",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_block_rows_line",
                table: "block_rows",
                sql: "(start_latitude IS NULL AND start_longitude IS NULL AND end_latitude IS NULL AND end_longitude IS NULL) OR (start_latitude BETWEEN -90 AND 90 AND end_latitude BETWEEN -90 AND 90 AND start_longitude BETWEEN -180 AND 180 AND end_longitude BETWEEN -180 AND 180)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_block_rows_line",
                table: "block_rows");

            migrationBuilder.DropColumn(
                name: "boundary_geojson",
                table: "farms");

            migrationBuilder.DropColumn(
                name: "boundary_geojson",
                table: "farm_blocks");

            migrationBuilder.DropColumn(
                name: "end_latitude",
                table: "block_rows");

            migrationBuilder.DropColumn(
                name: "end_longitude",
                table: "block_rows");

            migrationBuilder.DropColumn(
                name: "start_latitude",
                table: "block_rows");

            migrationBuilder.DropColumn(
                name: "start_longitude",
                table: "block_rows");
        }
    }
}
