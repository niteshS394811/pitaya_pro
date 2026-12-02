using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PitayaPro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRowsPestsAndRowTests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "row_id",
                table: "test_records",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "support_type",
                table: "block_rows",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "SinglePost");

            migrationBuilder.CreateTable(
                name: "pest_observations",
                columns: table => new
                {
                    pest_observation_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    block_id = table.Column<long>(type: "bigint", nullable: false),
                    row_id = table.Column<long>(type: "bigint", nullable: true),
                    plant_id = table.Column<long>(type: "bigint", nullable: true),
                    observation_date = table.Column<DateOnly>(type: "date", nullable: false),
                    pest_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    treatment = table.Column<string>(type: "text", nullable: true),
                    treatment_date = table.Column<DateOnly>(type: "date", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pest_observations", x => x.pest_observation_id);
                    table.CheckConstraint("ck_pest_observations_severity", "severity IN ('Present','Concern','Infestation')");
                    table.ForeignKey(
                        name: "FK_pest_observations_block_rows_row_id",
                        column: x => x.row_id,
                        principalTable: "block_rows",
                        principalColumn: "row_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_pest_observations_farm_blocks_block_id",
                        column: x => x.block_id,
                        principalTable: "farm_blocks",
                        principalColumn: "block_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_pest_observations_plants_plant_id",
                        column: x => x.plant_id,
                        principalTable: "plants",
                        principalColumn: "plant_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_test_records_row_id",
                table: "test_records",
                column: "row_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_block_rows_support_type",
                table: "block_rows",
                sql: "support_type IN ('SinglePost','Trellis')");

            migrationBuilder.CreateIndex(
                name: "ix_pest_observations_block_id_observation_date",
                table: "pest_observations",
                columns: new[] { "block_id", "observation_date" });

            migrationBuilder.CreateIndex(
                name: "ix_pest_observations_plant_id",
                table: "pest_observations",
                column: "plant_id");

            migrationBuilder.CreateIndex(
                name: "ix_pest_observations_row_id",
                table: "pest_observations",
                column: "row_id");

            migrationBuilder.AddForeignKey(
                name: "FK_test_records_block_rows_row_id",
                table: "test_records",
                column: "row_id",
                principalTable: "block_rows",
                principalColumn: "row_id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_test_records_block_rows_row_id",
                table: "test_records");

            migrationBuilder.DropTable(
                name: "pest_observations");

            migrationBuilder.DropIndex(
                name: "ix_test_records_row_id",
                table: "test_records");

            migrationBuilder.DropCheckConstraint(
                name: "ck_block_rows_support_type",
                table: "block_rows");

            migrationBuilder.DropColumn(
                name: "row_id",
                table: "test_records");

            migrationBuilder.DropColumn(
                name: "support_type",
                table: "block_rows");
        }
    }
}
