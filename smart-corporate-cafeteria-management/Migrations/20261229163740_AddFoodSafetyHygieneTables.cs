using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class AddFoodSafetyHygieneTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HygieneChecklists",
                columns: table => new
                {
                    HygieneChecklistId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TaskName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Category = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HygieneChecklists", x => x.HygieneChecklistId);
                });

            migrationBuilder.CreateTable(
                name: "HygieneExecutions",
                columns: table => new
                {
                    HygieneExecutionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    HygieneChecklistId = table.Column<int>(type: "int", nullable: false),
                    ExecutionDate = table.Column<DateTime>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CheckedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HygieneExecutions", x => x.HygieneExecutionId);
                    table.ForeignKey(
                        name: "FK_HygieneExecution_HygieneChecklist",
                        column: x => x.HygieneChecklistId,
                        principalTable: "HygieneChecklists",
                        principalColumn: "HygieneChecklistId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HygieneExecution_ExecutionDate",
                table: "HygieneExecutions",
                column: "ExecutionDate");

            migrationBuilder.CreateIndex(
                name: "IX_HygieneExecutions_HygieneChecklistId",
                table: "HygieneExecutions",
                column: "HygieneChecklistId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HygieneExecutions");

            migrationBuilder.DropTable(
                name: "HygieneChecklists");
        }
    }
}
