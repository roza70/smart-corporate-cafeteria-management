using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class AddQuickIngredientPlanner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IngredientPlan",
                columns: table => new
                {
                    IngredientPlanId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlanName = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    Notes = table.Column<string>(type: "varchar(500)", unicode: false, maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngredientPlan", x => x.IngredientPlanId);
                    table.ForeignKey(
                        name: "FK_IngredientPlan_ApplicationUser",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IngredientPlanItem",
                columns: table => new
                {
                    IngredientPlanItemId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IngredientPlanId = table.Column<int>(type: "int", nullable: false),
                    IngredientId = table.Column<int>(type: "int", nullable: false),
                    IngredientNameSnapshot = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    UnitSnapshot = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngredientPlanItem", x => x.IngredientPlanItemId);
                    table.ForeignKey(
                        name: "FK_IngredientPlanItem_Ingredient",
                        column: x => x.IngredientId,
                        principalTable: "Ingredient",
                        principalColumn: "IngredientID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IngredientPlanItem_IngredientPlan",
                        column: x => x.IngredientPlanId,
                        principalTable: "IngredientPlan",
                        principalColumn: "IngredientPlanId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IngredientPlan_CreatedByUserId",
                table: "IngredientPlan",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_IngredientPlanItem_IngredientId",
                table: "IngredientPlanItem",
                column: "IngredientId");

            migrationBuilder.CreateIndex(
                name: "IX_IngredientPlanItem_IngredientPlanId",
                table: "IngredientPlanItem",
                column: "IngredientPlanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IngredientPlanItem");

            migrationBuilder.DropTable(
                name: "IngredientPlan");
        }
    }
}
