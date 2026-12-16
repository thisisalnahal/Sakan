using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sakan.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddPropertyApprovalStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApprovalStatus",
                table: "Properties",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Approved");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Property_ApprovalStatus",
                table: "Properties",
                sql: "[ApprovalStatus] IN ('Pending','Approved','Rejected')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Property_ApprovalStatus",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "ApprovalStatus",
                table: "Properties");
        }
    }
}