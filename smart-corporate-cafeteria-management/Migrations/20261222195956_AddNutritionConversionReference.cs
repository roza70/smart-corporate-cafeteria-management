using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class AddNutritionConversionReference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ConversionIsApproximate",
                table: "IngredientNutrition",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ConversionSource",
                table: "IngredientNutrition",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DensityGPerMl",
                table: "IngredientNutrition",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);
            migrationBuilder.AddColumn<string>(
                name: "NutritionBasis",
                table: "IngredientNutrition",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "100g");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConversionIsApproximate",
                table: "IngredientNutrition");

            migrationBuilder.DropColumn(
                name: "ConversionSource",
                table: "IngredientNutrition");

            migrationBuilder.DropColumn(
                name: "DensityGPerMl",
                table: "IngredientNutrition");

            migrationBuilder.DropColumn(
                name: "NutritionBasis",
                table: "IngredientNutrition");
        }
    }
}
