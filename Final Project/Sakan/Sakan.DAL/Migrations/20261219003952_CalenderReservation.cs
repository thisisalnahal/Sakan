using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sakan.DAL.Migrations
{
    /// <inheritdoc />
    public partial class CalenderReservation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaxUnits",
                table: "ListingPrices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinUnits",
                table: "ListingPrices",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxUnits",
                table: "ListingPrices");

            migrationBuilder.DropColumn(
                name: "MinUnits",
                table: "ListingPrices");
        }
    }
}
