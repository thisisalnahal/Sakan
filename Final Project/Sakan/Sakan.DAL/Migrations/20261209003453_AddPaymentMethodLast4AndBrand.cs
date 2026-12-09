using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sakan.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentMethodLast4AndBrand : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Brand",
                table: "PaymentMethods",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Visa");

            migrationBuilder.Sql("UPDATE [PaymentMethods] SET [Brand] = 'Wallet' WHERE [MethodType] = 'Wallet'");

            migrationBuilder.AddColumn<string>(
                name: "Last4",
                table: "PaymentMethods",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: false,
                defaultValue: "0000");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Brand",
                table: "PaymentMethods");

            migrationBuilder.DropColumn(
                name: "Last4",
                table: "PaymentMethods");
        }
    }
}
