using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class AddKitchenTaskCreator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CreatedByUserId",
                table: "KitchenTask",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_KitchenTask_CreatedByUserId",
                table: "KitchenTask",
                column: "CreatedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_KitchenTask_ApplicationUser",
                table: "KitchenTask",
                column: "CreatedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_KitchenTask_ApplicationUser",
                table: "KitchenTask");

            migrationBuilder.DropIndex(
                name: "IX_KitchenTask_CreatedByUserId",
                table: "KitchenTask");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "KitchenTask");
        }
    }
}
