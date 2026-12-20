using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class AddFoodWasteManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FoodWastes",
                columns: table => new
                {
                    FoodWasteId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WasteDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FoodName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PreparedQuantityGrams = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ServedQuantityGrams = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    EdibleSurplusGrams = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    UnsafeWasteGrams = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    WasteReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedByUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FoodWastes", x => x.FoodWasteId);
                    table.ForeignKey(
                        name: "FK_FoodWastes_AspNetUsers_RecordedByUserId",
                        column: x => x.RecordedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FoodWastes_RecordedByUserId",
                table: "FoodWastes",
                column: "RecordedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FoodWastes");
        }
    }
}
