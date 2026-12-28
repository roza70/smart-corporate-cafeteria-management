using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class AddMultipleIngredientNutritionProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UQ_RecipeIngredient_Recipe_Ingredient",
                table: "RecipeIngredient");

            migrationBuilder.DropIndex(
                name: "UQ_IngredientNutrition_IngredientId",
                table: "IngredientNutrition");

            migrationBuilder.AddColumn<int>(
                name: "IngredientNutritionId",
                table: "RecipeIngredient",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProfileName",
                table: "IngredientNutrition",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Default");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeIngredient_IngredientNutritionId",
                table: "RecipeIngredient",
                column: "IngredientNutritionId");

            migrationBuilder.CreateIndex(
                name: "UQ_RecipeIngredient_Recipe_NutritionProfile",
                table: "RecipeIngredient",
                columns: new[] { "RecipeId", "IngredientNutritionId" },
                unique: true,
                filter: "[IngredientNutritionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UQ_IngredientNutrition_Ingredient_Profile",
                table: "IngredientNutrition",
                columns: new[] { "IngredientId", "ProfileName" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_RecipeIngredient_IngredientNutrition",
                table: "RecipeIngredient",
                column: "IngredientNutritionId",
                principalTable: "IngredientNutrition",
                principalColumn: "IngredientNutritionId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RecipeIngredient_IngredientNutrition",
                table: "RecipeIngredient");

            migrationBuilder.DropIndex(
                name: "IX_RecipeIngredient_IngredientNutritionId",
                table: "RecipeIngredient");

            migrationBuilder.DropIndex(
                name: "UQ_RecipeIngredient_Recipe_NutritionProfile",
                table: "RecipeIngredient");

            migrationBuilder.DropIndex(
                name: "UQ_IngredientNutrition_Ingredient_Profile",
                table: "IngredientNutrition");

            migrationBuilder.DropColumn(
                name: "IngredientNutritionId",
                table: "RecipeIngredient");

            migrationBuilder.DropColumn(
                name: "ProfileName",
                table: "IngredientNutrition");

            migrationBuilder.CreateIndex(
                name: "UQ_RecipeIngredient_Recipe_Ingredient",
                table: "RecipeIngredient",
                columns: new[] { "RecipeId", "IngredientId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_IngredientNutrition_IngredientId",
                table: "IngredientNutrition",
                column: "IngredientId",
                unique: true);
        }
    }
}
