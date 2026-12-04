using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrailTrkr.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomTrailMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "elevation_gain_feet",
                table: "trails",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "estimated_duration_minutes",
                table: "trails",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "park_or_region",
                table: "trails",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "tags",
                table: "trails",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'::text[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "elevation_gain_feet",
                table: "trails");

            migrationBuilder.DropColumn(
                name: "estimated_duration_minutes",
                table: "trails");

            migrationBuilder.DropColumn(
                name: "park_or_region",
                table: "trails");

            migrationBuilder.DropColumn(
                name: "tags",
                table: "trails");
        }
    }
}
