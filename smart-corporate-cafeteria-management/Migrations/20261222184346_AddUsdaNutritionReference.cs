using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class AddUsdaNutritionReference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DataSource",
                table: "IngredientNutrition",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FdcId",
                table: "IngredientNutrition",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UsdaDataType",
                table: "IngredientNutrition",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UsdaFoodDescription",
                table: "IngredientNutrition",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DataSource",
                table: "IngredientNutrition");

            migrationBuilder.DropColumn(
                name: "FdcId",
                table: "IngredientNutrition");

            migrationBuilder.DropColumn(
                name: "UsdaDataType",
                table: "IngredientNutrition");

            migrationBuilder.DropColumn(
                name: "UsdaFoodDescription",
                table: "IngredientNutrition");
        }
    }
}
