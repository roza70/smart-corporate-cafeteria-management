using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class ExpandExpenseCategorySeeds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 1,
                column: "Name",
                value: "Grocery & Food Ingredients");

            migrationBuilder.UpdateData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 2,
                column: "Name",
                value: "Gas & Fuel");

            migrationBuilder.UpdateData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 5,
                column: "Name",
                value: "Maintenance & Repair");

            migrationBuilder.UpdateData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 6,
                column: "Name",
                value: "Transportation & Delivery");

            migrationBuilder.UpdateData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 7,
                column: "Name",
                value: "Other Expenses");

            migrationBuilder.InsertData(
                table: "ExpenseCategory",
                columns: new[] { "ExpenseCategoryId", "Code", "CreatedAt", "Description", "IsActive", "IsSystem", "Name" },
                values: new object[,]
                {
                    { 8, "CLEANING_HYGIENE", new DateTime(2026, 12, 28, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, "Cleaning & Hygiene" },
                    { 9, "KITCHEN_CONSUMABLES", new DateTime(2026, 12, 28, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, "Kitchen Consumables" },
                    { 10, "KITCHEN_EQUIPMENT", new DateTime(2026, 12, 28, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, "Kitchen Equipment & Utensils" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 10);

            migrationBuilder.UpdateData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 1,
                column: "Name",
                value: "Grocery");

            migrationBuilder.UpdateData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 2,
                column: "Name",
                value: "Gas");

            migrationBuilder.UpdateData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 5,
                column: "Name",
                value: "Maintenance");

            migrationBuilder.UpdateData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 6,
                column: "Name",
                value: "Transport");

            migrationBuilder.UpdateData(
                table: "ExpenseCategory",
                keyColumn: "ExpenseCategoryId",
                keyValue: 7,
                column: "Name",
                value: "Other");
        }
    }
}
