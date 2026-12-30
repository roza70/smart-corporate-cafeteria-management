using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class AddTemperatureReadings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TemperatureReadings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StorageUnit = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    StorageType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Temperature = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    Minimum = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    Maximum = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    HygieneExecutionExecutionId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TemperatureReadings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TemperatureReadings_HygieneExecutions_HygieneExecutionExecutionId",
                        column: x => x.HygieneExecutionExecutionId,
                        principalTable: "HygieneExecutions",
                        principalColumn: "ExecutionId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_TemperatureReadings_HygieneExecutionExecutionId",
                table: "TemperatureReadings",
                column: "HygieneExecutionExecutionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TemperatureReadings");
        }
    }
}
