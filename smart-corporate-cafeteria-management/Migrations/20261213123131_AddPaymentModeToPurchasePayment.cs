
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentModeToPurchasePayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PaymentMode",
                table: "PurchasePayment",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Real");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PaymentMode",
                table: "PurchasePayment");
        }
    }
}
