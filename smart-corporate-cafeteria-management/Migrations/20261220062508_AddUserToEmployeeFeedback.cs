using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class AddUserToEmployeeFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_EmployeeFeedback_CollectionID",
                table: "EmployeeFeedbacks");

            migrationBuilder.AlterColumn<int>(
                name: "CollectionID",
                table: "EmployeeFeedbacks",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "EmployeeFeedbacks",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeFeedbacks_UserId",
                table: "EmployeeFeedbacks",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UQ_EmployeeFeedback_CollectionID",
                table: "EmployeeFeedbacks",
                column: "CollectionID",
                unique: true,
                filter: "[CollectionID] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeFeedback_ApplicationUser",
                table: "EmployeeFeedbacks",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeFeedback_ApplicationUser",
                table: "EmployeeFeedbacks");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeFeedbacks_UserId",
                table: "EmployeeFeedbacks");

            migrationBuilder.DropIndex(
                name: "UQ_EmployeeFeedback_CollectionID",
                table: "EmployeeFeedbacks");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "EmployeeFeedbacks");

            migrationBuilder.AlterColumn<int>(
                name: "CollectionID",
                table: "EmployeeFeedbacks",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "UQ_EmployeeFeedback_CollectionID",
                table: "EmployeeFeedbacks",
                column: "CollectionID",
                unique: true);
        }
    }
}
