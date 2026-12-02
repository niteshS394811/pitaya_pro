using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PitayaPro.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDataModelV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "canonical_variety_id",
                table: "varieties",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_unidentified",
                table: "varieties",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "position_in_row",
                table: "plants",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "row_id",
                table: "plants",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source",
                table: "plants",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "orientation_degrees",
                table: "farm_blocks",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "block_rows",
                columns: table => new
                {
                    row_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    block_id = table.Column<long>(type: "bigint", nullable: false),
                    row_label = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    orientation_degrees = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    length_m = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    post_spacing_m = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    row_spacing_m = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_block_rows", x => x.row_id);
                    table.CheckConstraint("ck_block_rows_orientation", "orientation_degrees IS NULL OR (orientation_degrees >= 0 AND orientation_degrees < 360)");
                    table.CheckConstraint("ck_block_rows_sizes", "(length_m IS NULL OR length_m >= 0) AND (post_spacing_m IS NULL OR post_spacing_m >= 0) AND (row_spacing_m IS NULL OR row_spacing_m >= 0)");
                    table.ForeignKey(
                        name: "FK_block_rows_farm_blocks_block_id",
                        column: x => x.block_id,
                        principalTable: "farm_blocks",
                        principalColumn: "block_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "fertiliser_products",
                columns: table => new
                {
                    product_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    product_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    brand = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    fertiliser_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    nutrient_n = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    nutrient_p = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    nutrient_k = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    nutrient_ca = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    nutrient_mg = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true),
                    nutrient_s = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fertiliser_products", x => x.product_id);
                    table.CheckConstraint("ck_fertiliser_products_nutrients", "(nutrient_n IS NULL OR nutrient_n BETWEEN 0 AND 100) AND (nutrient_p IS NULL OR nutrient_p BETWEEN 0 AND 100) AND (nutrient_k IS NULL OR nutrient_k BETWEEN 0 AND 100) AND (nutrient_ca IS NULL OR nutrient_ca BETWEEN 0 AND 100) AND (nutrient_mg IS NULL OR nutrient_mg BETWEEN 0 AND 100) AND (nutrient_s IS NULL OR nutrient_s BETWEEN 0 AND 100)");
                });

            migrationBuilder.CreateTable(
                name: "flowering_events",
                columns: table => new
                {
                    flowering_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    plant_id = table.Column<long>(type: "bigint", nullable: false),
                    variety_id = table.Column<long>(type: "bigint", nullable: true),
                    block_id = table.Column<long>(type: "bigint", nullable: true),
                    budding_date = table.Column<DateOnly>(type: "date", nullable: true),
                    flowering_date = table.Column<DateOnly>(type: "date", nullable: true),
                    pollination_date = table.Column<DateOnly>(type: "date", nullable: true),
                    fruit_picking_date = table.Column<DateOnly>(type: "date", nullable: true),
                    pollination_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    pollen_variety_id = table.Column<long>(type: "bigint", nullable: true),
                    weather_notes = table.Column<string>(type: "text", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    moon_phase = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_flowering_events", x => x.flowering_id);
                    table.CheckConstraint("ck_flowering_events_bud_before_flower", "budding_date IS NULL OR flowering_date IS NULL OR flowering_date >= budding_date");
                    table.CheckConstraint("ck_flowering_events_flower_before_pick", "flowering_date IS NULL OR fruit_picking_date IS NULL OR fruit_picking_date >= flowering_date");
                    table.ForeignKey(
                        name: "FK_flowering_events_farm_blocks_block_id",
                        column: x => x.block_id,
                        principalTable: "farm_blocks",
                        principalColumn: "block_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_flowering_events_plants_plant_id",
                        column: x => x.plant_id,
                        principalTable: "plants",
                        principalColumn: "plant_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_flowering_events_varieties_pollen_variety_id",
                        column: x => x.pollen_variety_id,
                        principalTable: "varieties",
                        principalColumn: "variety_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_flowering_events_varieties_variety_id",
                        column: x => x.variety_id,
                        principalTable: "varieties",
                        principalColumn: "variety_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pruning_records",
                columns: table => new
                {
                    pruning_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    plant_id = table.Column<long>(type: "bigint", nullable: true),
                    block_id = table.Column<long>(type: "bigint", nullable: true),
                    pruning_date = table.Column<DateOnly>(type: "date", nullable: false),
                    pruning_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    amount_removed_kg = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    waste_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    regrowth_observation = table.Column<string>(type: "text", nullable: true),
                    flowering_response = table.Column<string>(type: "text", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pruning_records", x => x.pruning_id);
                    table.CheckConstraint("ck_pruning_records_amount", "amount_removed_kg IS NULL OR amount_removed_kg >= 0");
                    table.ForeignKey(
                        name: "FK_pruning_records_farm_blocks_block_id",
                        column: x => x.block_id,
                        principalTable: "farm_blocks",
                        principalColumn: "block_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_pruning_records_plants_plant_id",
                        column: x => x.plant_id,
                        principalTable: "plants",
                        principalColumn: "plant_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "test_records",
                columns: table => new
                {
                    test_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    farm_id = table.Column<long>(type: "bigint", nullable: false),
                    block_id = table.Column<long>(type: "bigint", nullable: true),
                    variety_id = table.Column<long>(type: "bigint", nullable: true),
                    plant_id = table.Column<long>(type: "bigint", nullable: true),
                    test_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    sample_label = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    plant_part = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    lab_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    lab_file_no = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    analysis_package = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    sample_date = table.Column<DateOnly>(type: "date", nullable: true),
                    date_received = table.Column<DateOnly>(type: "date", nullable: true),
                    result_date = table.Column<DateOnly>(type: "date", nullable: true),
                    crop_stage = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    latitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    longitude = table.Column<decimal>(type: "numeric(9,6)", precision: 9, scale: 6, nullable: true),
                    report_url = table.Column<string>(type: "text", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_test_records", x => x.test_id);
                    table.CheckConstraint("ck_test_records_latitude", "latitude IS NULL OR latitude BETWEEN -90 AND 90");
                    table.CheckConstraint("ck_test_records_longitude", "longitude IS NULL OR longitude BETWEEN -180 AND 180");
                    table.CheckConstraint("ck_test_records_type", "test_type IN ('SOIL','LEAF')");
                    table.ForeignKey(
                        name: "FK_test_records_farm_blocks_block_id",
                        column: x => x.block_id,
                        principalTable: "farm_blocks",
                        principalColumn: "block_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_test_records_farms_farm_id",
                        column: x => x.farm_id,
                        principalTable: "farms",
                        principalColumn: "farm_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_test_records_plants_plant_id",
                        column: x => x.plant_id,
                        principalTable: "plants",
                        principalColumn: "plant_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_test_records_varieties_variety_id",
                        column: x => x.variety_id,
                        principalTable: "varieties",
                        principalColumn: "variety_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "weather_records",
                columns: table => new
                {
                    weather_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    farm_id = table.Column<long>(type: "bigint", nullable: false),
                    record_date = table.Column<DateOnly>(type: "date", nullable: false),
                    temperature_min = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    temperature_max = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    rainfall_mm = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    humidity = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    record_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Observed"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_weather_records", x => x.weather_id);
                    table.CheckConstraint("ck_weather_records_humidity", "humidity IS NULL OR humidity BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_weather_records_rainfall", "rainfall_mm IS NULL OR rainfall_mm >= 0");
                    table.CheckConstraint("ck_weather_records_record_type", "record_type IN ('Observed','Forecast')");
                    table.CheckConstraint("ck_weather_records_temp_range", "temperature_min IS NULL OR temperature_max IS NULL OR temperature_min <= temperature_max");
                    table.ForeignKey(
                        name: "FK_weather_records_farms_farm_id",
                        column: x => x.farm_id,
                        principalTable: "farms",
                        principalColumn: "farm_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "fertiliser_applications",
                columns: table => new
                {
                    application_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    farm_id = table.Column<long>(type: "bigint", nullable: false),
                    block_id = table.Column<long>(type: "bigint", nullable: true),
                    product_id = table.Column<long>(type: "bigint", nullable: true),
                    application_date = table.Column<DateOnly>(type: "date", nullable: false),
                    application_rate = table.Column<decimal>(type: "numeric(10,3)", precision: 10, scale: 3, nullable: true),
                    rate_unit = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    application_method = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    purpose = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fertiliser_applications", x => x.application_id);
                    table.CheckConstraint("ck_fertiliser_applications_rate", "application_rate IS NULL OR application_rate >= 0");
                    table.ForeignKey(
                        name: "FK_fertiliser_applications_farm_blocks_block_id",
                        column: x => x.block_id,
                        principalTable: "farm_blocks",
                        principalColumn: "block_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_fertiliser_applications_farms_farm_id",
                        column: x => x.farm_id,
                        principalTable: "farms",
                        principalColumn: "farm_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_fertiliser_applications_fertiliser_products_product_id",
                        column: x => x.product_id,
                        principalTable: "fertiliser_products",
                        principalColumn: "product_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fruit_results",
                columns: table => new
                {
                    fruit_result_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    flowering_id = table.Column<long>(type: "bigint", nullable: false),
                    fruit_set_count = table.Column<int>(type: "integer", nullable: true),
                    fruit_aborted_count = table.Column<int>(type: "integer", nullable: true),
                    total_harvested = table.Column<int>(type: "integer", nullable: true),
                    total_weight_kg = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    average_weight_g = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    fruit_size = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    flesh_colour = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    skin_colour = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    brix = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: true),
                    taste_notes = table.Column<string>(type: "text", nullable: true),
                    texture_notes = table.Column<string>(type: "text", nullable: true),
                    shelf_life_notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fruit_results", x => x.fruit_result_id);
                    table.CheckConstraint("ck_fruit_results_brix", "brix IS NULL OR brix BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_fruit_results_counts", "(fruit_set_count IS NULL OR fruit_set_count >= 0) AND (fruit_aborted_count IS NULL OR fruit_aborted_count >= 0) AND (total_harvested IS NULL OR total_harvested >= 0)");
                    table.CheckConstraint("ck_fruit_results_weights", "(total_weight_kg IS NULL OR total_weight_kg >= 0) AND (average_weight_g IS NULL OR average_weight_g >= 0)");
                    table.ForeignKey(
                        name: "FK_fruit_results_flowering_events_flowering_id",
                        column: x => x.flowering_id,
                        principalTable: "flowering_events",
                        principalColumn: "flowering_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "test_results",
                columns: table => new
                {
                    result_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    test_id = table.Column<long>(type: "bigint", nullable: false),
                    analyte_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    value = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: false),
                    unit = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    range_min = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true),
                    range_max = table.Column<decimal>(type: "numeric(12,4)", precision: 12, scale: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_test_results", x => x.result_id);
                    table.CheckConstraint("ck_test_results_range", "range_min IS NULL OR range_max IS NULL OR range_min <= range_max");
                    table.ForeignKey(
                        name: "FK_test_results_test_records_test_id",
                        column: x => x.test_id,
                        principalTable: "test_records",
                        principalColumn: "test_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "weather_remarks",
                columns: table => new
                {
                    remark_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    farm_id = table.Column<long>(type: "bigint", nullable: false),
                    block_id = table.Column<long>(type: "bigint", nullable: true),
                    remark_date = table.Column<DateOnly>(type: "date", nullable: false),
                    weather_record_id = table.Column<long>(type: "bigint", nullable: true),
                    event_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    remark = table.Column<string>(type: "text", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_weather_remarks", x => x.remark_id);
                    table.CheckConstraint("ck_weather_remarks_severity", "severity IS NULL OR severity IN ('Light','Moderate','Severe')");
                    table.ForeignKey(
                        name: "FK_weather_remarks_AspNetUsers_created_by",
                        column: x => x.created_by,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_weather_remarks_farm_blocks_block_id",
                        column: x => x.block_id,
                        principalTable: "farm_blocks",
                        principalColumn: "block_id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_weather_remarks_farms_farm_id",
                        column: x => x.farm_id,
                        principalTable: "farms",
                        principalColumn: "farm_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_weather_remarks_weather_records_weather_record_id",
                        column: x => x.weather_record_id,
                        principalTable: "weather_records",
                        principalColumn: "weather_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_varieties_canonical_variety_id",
                table: "varieties",
                column: "canonical_variety_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_varieties_not_own_canonical",
                table: "varieties",
                sql: "canonical_variety_id IS NULL OR canonical_variety_id <> variety_id");

            migrationBuilder.CreateIndex(
                name: "ix_plants_row_id_position",
                table: "plants",
                columns: new[] { "row_id", "position_in_row" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_plants_position",
                table: "plants",
                sql: "position_in_row IS NULL OR position_in_row > 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_farm_blocks_orientation",
                table: "farm_blocks",
                sql: "orientation_degrees IS NULL OR (orientation_degrees >= 0 AND orientation_degrees < 360)");

            migrationBuilder.CreateIndex(
                name: "ux_block_rows_block_id_row_label",
                table: "block_rows",
                columns: new[] { "block_id", "row_label" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fertiliser_applications_block_id",
                table: "fertiliser_applications",
                column: "block_id");

            migrationBuilder.CreateIndex(
                name: "ix_fertiliser_applications_farm_id_date",
                table: "fertiliser_applications",
                columns: new[] { "farm_id", "application_date" });

            migrationBuilder.CreateIndex(
                name: "IX_fertiliser_applications_product_id",
                table: "fertiliser_applications",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_flowering_events_block_id",
                table: "flowering_events",
                column: "block_id");

            migrationBuilder.CreateIndex(
                name: "ix_flowering_events_plant_id_flowering_date",
                table: "flowering_events",
                columns: new[] { "plant_id", "flowering_date" });

            migrationBuilder.CreateIndex(
                name: "IX_flowering_events_pollen_variety_id",
                table: "flowering_events",
                column: "pollen_variety_id");

            migrationBuilder.CreateIndex(
                name: "IX_flowering_events_variety_id",
                table: "flowering_events",
                column: "variety_id");

            migrationBuilder.CreateIndex(
                name: "IX_fruit_results_flowering_id",
                table: "fruit_results",
                column: "flowering_id");

            migrationBuilder.CreateIndex(
                name: "ix_pruning_records_block_id_date",
                table: "pruning_records",
                columns: new[] { "block_id", "pruning_date" });

            migrationBuilder.CreateIndex(
                name: "IX_pruning_records_plant_id",
                table: "pruning_records",
                column: "plant_id");

            migrationBuilder.CreateIndex(
                name: "IX_test_records_block_id",
                table: "test_records",
                column: "block_id");

            migrationBuilder.CreateIndex(
                name: "ix_test_records_farm_id_sample_date",
                table: "test_records",
                columns: new[] { "farm_id", "sample_date" });

            migrationBuilder.CreateIndex(
                name: "IX_test_records_plant_id",
                table: "test_records",
                column: "plant_id");

            migrationBuilder.CreateIndex(
                name: "IX_test_records_variety_id",
                table: "test_records",
                column: "variety_id");

            migrationBuilder.CreateIndex(
                name: "ux_test_results_test_id_analyte",
                table: "test_results",
                columns: new[] { "test_id", "analyte_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_weather_records_farm_id_record_date_type",
                table: "weather_records",
                columns: new[] { "farm_id", "record_date", "record_type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_weather_remarks_block_id",
                table: "weather_remarks",
                column: "block_id");

            migrationBuilder.CreateIndex(
                name: "IX_weather_remarks_created_by",
                table: "weather_remarks",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_weather_remarks_farm_id_remark_date",
                table: "weather_remarks",
                columns: new[] { "farm_id", "remark_date" });

            migrationBuilder.CreateIndex(
                name: "IX_weather_remarks_weather_record_id",
                table: "weather_remarks",
                column: "weather_record_id");

            migrationBuilder.AddForeignKey(
                name: "FK_plants_block_rows_row_id",
                table: "plants",
                column: "row_id",
                principalTable: "block_rows",
                principalColumn: "row_id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_varieties_varieties_canonical_variety_id",
                table: "varieties",
                column: "canonical_variety_id",
                principalTable: "varieties",
                principalColumn: "variety_id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_plants_block_rows_row_id",
                table: "plants");

            migrationBuilder.DropForeignKey(
                name: "FK_varieties_varieties_canonical_variety_id",
                table: "varieties");

            migrationBuilder.DropTable(
                name: "block_rows");

            migrationBuilder.DropTable(
                name: "fertiliser_applications");

            migrationBuilder.DropTable(
                name: "fruit_results");

            migrationBuilder.DropTable(
                name: "pruning_records");

            migrationBuilder.DropTable(
                name: "test_results");

            migrationBuilder.DropTable(
                name: "weather_remarks");

            migrationBuilder.DropTable(
                name: "fertiliser_products");

            migrationBuilder.DropTable(
                name: "flowering_events");

            migrationBuilder.DropTable(
                name: "test_records");

            migrationBuilder.DropTable(
                name: "weather_records");

            migrationBuilder.DropIndex(
                name: "ix_varieties_canonical_variety_id",
                table: "varieties");

            migrationBuilder.DropCheckConstraint(
                name: "ck_varieties_not_own_canonical",
                table: "varieties");

            migrationBuilder.DropIndex(
                name: "ix_plants_row_id_position",
                table: "plants");

            migrationBuilder.DropCheckConstraint(
                name: "ck_plants_position",
                table: "plants");

            migrationBuilder.DropCheckConstraint(
                name: "ck_farm_blocks_orientation",
                table: "farm_blocks");

            migrationBuilder.DropColumn(
                name: "canonical_variety_id",
                table: "varieties");

            migrationBuilder.DropColumn(
                name: "is_unidentified",
                table: "varieties");

            migrationBuilder.DropColumn(
                name: "position_in_row",
                table: "plants");

            migrationBuilder.DropColumn(
                name: "row_id",
                table: "plants");

            migrationBuilder.DropColumn(
                name: "source",
                table: "plants");

            migrationBuilder.DropColumn(
                name: "orientation_degrees",
                table: "farm_blocks");
        }
    }
}
