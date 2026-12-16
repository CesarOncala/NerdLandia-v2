using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NerdLandia.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSteam : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SteamId",
                table: "AspNetUsers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_user_lists_owner_steam",
                table: "user_lists",
                column: "OwnerId",
                unique: true,
                filter: "\"Kind\" = 'Steam'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_user_lists_owner_steam",
                table: "user_lists");

            migrationBuilder.DropColumn(
                name: "SteamId",
                table: "AspNetUsers");
        }
    }
}
