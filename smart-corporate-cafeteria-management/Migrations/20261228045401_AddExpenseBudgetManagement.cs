using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class AddExpenseBudgetManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExpenseCategory",
                columns: table => new
                {
                    ExpenseCategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsSystem = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseCategory", x => x.ExpenseCategoryId);
                });

            migrationBuilder.CreateTable(
                name: "Budget",
                columns: table => new
                {
                    BudgetId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExpenseCategoryId = table.Column<int>(type: "int", nullable: false),
                    PeriodType = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StartDate = table.Column<DateTime>(type: "date", nullable: false),
                    EndDate = table.Column<DateTime>(type: "date", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Budget", x => x.BudgetId);
                    table.CheckConstraint("CK_Budget_Amount_Positive", "[Amount] > 0");
                    table.CheckConstraint("CK_Budget_DateRange", "[EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_Budget_PeriodType", "[PeriodType] IN ('Monthly', 'Yearly')");
                    table.ForeignKey(
                        name: "FK_Budget_ApplicationUser",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Budget_ExpenseCategory",
                        column: x => x.ExpenseCategoryId,
                        principalTable: "ExpenseCategory",
                        principalColumn: "ExpenseCategoryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Expense",
                columns: table => new
                {
                    ExpenseId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ExpenseCategoryId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ExpenseDate = table.Column<DateTime>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SupplierId = table.Column<int>(type: "int", nullable: true),
                    ReceiptPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GroceryPurchaseId = table.Column<int>(type: "int", nullable: true),
                    IsVoided = table.Column<bool>(type: "bit", nullable: false),
                    VoidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Expense", x => x.ExpenseId);
                    table.CheckConstraint("CK_Expense_Amount_Positive", "[Amount] > 0");
                    table.CheckConstraint("CK_Expense_SourcePurchaseMatch", "([SourceType] = 'Manual' AND [GroceryPurchaseId] IS NULL) OR ([SourceType] = 'GroceryPurchase' AND [GroceryPurchaseId] IS NOT NULL)");
                    table.CheckConstraint("CK_Expense_SourceType", "[SourceType] IN ('Manual', 'GroceryPurchase')");
                    table.CheckConstraint("CK_Expense_VoidFields", "([IsVoided] = 0 AND [VoidedAt] IS NULL AND [VoidReason] IS NULL) OR ([IsVoided] = 1 AND [VoidedAt] IS NOT NULL AND [VoidReason] IS NOT NULL AND LEN(LTRIM(RTRIM([VoidReason]))) > 0)");
                    table.ForeignKey(
                        name: "FK_Expense_ApplicationUser",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Expense_ExpenseCategory",
                        column: x => x.ExpenseCategoryId,
                        principalTable: "ExpenseCategory",
                        principalColumn: "ExpenseCategoryId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Expense_GroceryPurchase",
                        column: x => x.GroceryPurchaseId,
                        principalTable: "GroceryPurchase",
                        principalColumn: "PurchaseId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Expense_Supplier",
                        column: x => x.SupplierId,
                        principalTable: "Supplier",
                        principalColumn: "SupplierID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ExpensePayment",
                columns: table => new
                {
                    ExpensePaymentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExpenseId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "date", nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PurchasePaymentId = table.Column<int>(type: "int", nullable: true),
                    RecordedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpensePayment", x => x.ExpensePaymentId);
                    table.CheckConstraint("CK_ExpensePayment_Amount_Positive", "[Amount] > 0");
                    table.ForeignKey(
                        name: "FK_ExpensePayment_ApplicationUser",
                        column: x => x.RecordedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExpensePayment_Expense",
                        column: x => x.ExpenseId,
                        principalTable: "Expense",
                        principalColumn: "ExpenseId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExpensePayment_PurchasePayment",
                        column: x => x.PurchasePaymentId,
                        principalTable: "PurchasePayment",
                        principalColumn: "PurchasePaymentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ExpenseCategory",
                columns: new[] { "ExpenseCategoryId", "Code", "CreatedAt", "Description", "IsActive", "IsSystem", "Name" },
                values: new object[,]
                {
                    { 1, "GROCERY", new DateTime(2026, 12, 28, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, "Grocery" },
                    { 2, "GAS", new DateTime(2026, 12, 28, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, "Gas" },
                    { 3, "ELECTRICITY", new DateTime(2026, 12, 28, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, "Electricity" },
                    { 4, "WATER", new DateTime(2026, 12, 28, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, "Water" },
                    { 5, "MAINTENANCE", new DateTime(2026, 12, 28, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, "Maintenance" },
                    { 6, "TRANSPORT", new DateTime(2026, 12, 28, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, "Transport" },
                    { 7, "OTHER", new DateTime(2026, 12, 28, 0, 0, 0, 0, DateTimeKind.Utc), null, true, true, "Other" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Budget_Category_Active_Dates",
                table: "Budget",
                columns: new[] { "ExpenseCategoryId", "IsActive", "StartDate", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Budget_CreatedByUserId",
                table: "Budget",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "UQ_Budget_Category_Period_StartDate",
                table: "Budget",
                columns: new[] { "ExpenseCategoryId", "PeriodType", "StartDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Expense_Category_Date_Voided",
                table: "Expense",
                columns: new[] { "ExpenseCategoryId", "ExpenseDate", "IsVoided" });

            migrationBuilder.CreateIndex(
                name: "IX_Expense_CreatedByUserId",
                table: "Expense",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Expense_SupplierId",
                table: "Expense",
                column: "SupplierId");

            migrationBuilder.CreateIndex(
                name: "UQ_Expense_GroceryPurchase",
                table: "Expense",
                column: "GroceryPurchaseId",
                unique: true,
                filter: "[GroceryPurchaseId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UQ_ExpenseCategory_Code",
                table: "ExpenseCategory",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExpensePayment_Expense_Date",
                table: "ExpensePayment",
                columns: new[] { "ExpenseId", "PaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ExpensePayment_RecordedByUserId",
                table: "ExpensePayment",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "UQ_ExpensePayment_PurchasePayment",
                table: "ExpensePayment",
                column: "PurchasePaymentId",
                unique: true,
                filter: "[PurchasePaymentId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Budget");

            migrationBuilder.DropTable(
                name: "ExpensePayment");

            migrationBuilder.DropTable(
                name: "Expense");

            migrationBuilder.DropTable(
                name: "ExpenseCategory");
        }
    }
}
