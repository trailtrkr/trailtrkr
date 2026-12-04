using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrailTrkr.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddTrailOwnershipAndSharing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_shared",
                table: "trails",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "owner_user_id",
                table: "trails",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_trails_owner_user_id",
                table: "trails",
                column: "owner_user_id");

            migrationBuilder.AddForeignKey(
                name: "fk_trails_asp_net_users_owner_user_id",
                table: "trails",
                column: "owner_user_id",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_trails_asp_net_users_owner_user_id",
                table: "trails");

            migrationBuilder.DropIndex(
                name: "ix_trails_owner_user_id",
                table: "trails");

            migrationBuilder.DropColumn(
                name: "is_shared",
                table: "trails");

            migrationBuilder.DropColumn(
                name: "owner_user_id",
                table: "trails");
        }
    }
}
