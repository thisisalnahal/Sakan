using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sakan.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AdminNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PlaceId",
                table: "PropertyAddresses",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PlaceId",
                table: "PropertyAddresses");
        }
    }
}
