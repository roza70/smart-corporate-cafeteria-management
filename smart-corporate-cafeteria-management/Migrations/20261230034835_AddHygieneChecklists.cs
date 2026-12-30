using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace smart_corporate_cafeteria_management.Migrations
{
    /// <inheritdoc />
    public partial class AddHygieneChecklists : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HygieneExecution_HygieneChecklist",
                table: "HygieneExecutions");

            migrationBuilder.DropIndex(
                name: "IX_HygieneExecution_ExecutionDate",
                table: "HygieneExecutions");

            migrationBuilder.DropIndex(
                name: "IX_HygieneExecutions_HygieneChecklistId",
                table: "HygieneExecutions");

            migrationBuilder.DropColumn(
                name: "CheckedByUserId",
                table: "HygieneExecutions");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "HygieneChecklists");

            migrationBuilder.RenameColumn(
                name: "HygieneChecklistId",
                table: "HygieneExecutions",
                newName: "ChecklistId");

            migrationBuilder.RenameColumn(
                name: "HygieneExecutionId",
                table: "HygieneExecutions",
                newName: "ExecutionId");

            migrationBuilder.RenameColumn(
                name: "TaskName",
                table: "HygieneChecklists",
                newName: "Activity");

            migrationBuilder.RenameColumn(
                name: "Description",
                table: "HygieneChecklists",
                newName: "Notes");

            migrationBuilder.RenameColumn(
                name: "HygieneChecklistId",
                table: "HygieneChecklists",
                newName: "ChecklistId");

            migrationBuilder.AddColumn<DateTime>(
                name: "RecordedAt",
                table: "HygieneExecutions",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "RecordedByUserId",
                table: "HygieneExecutions",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                table: "HygieneChecklists",
                type: "bit",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldDefaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Area",
                table: "HygieneChecklists",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "AssignedStaffId",
                table: "HygieneChecklists",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "HygieneChecklists",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Frequency",
                table: "HygieneChecklists",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_HygieneExecutions_ChecklistId_ExecutionDate",
                table: "HygieneExecutions",
                columns: new[] { "ChecklistId", "ExecutionDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HygieneExecutions_RecordedByUserId",
                table: "HygieneExecutions",
                column: "RecordedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_HygieneChecklists_AssignedStaffId",
                table: "HygieneChecklists",
                column: "AssignedStaffId");

            migrationBuilder.AddForeignKey(
                name: "FK_HygieneChecklists_CafeteriaStaff_AssignedStaffId",
                table: "HygieneChecklists",
                column: "AssignedStaffId",
                principalTable: "CafeteriaStaff",
                principalColumn: "StaffID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_HygieneExecutions_AspNetUsers_RecordedByUserId",
                table: "HygieneExecutions",
                column: "RecordedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_HygieneExecutions_HygieneChecklists_ChecklistId",
                table: "HygieneExecutions",
                column: "ChecklistId",
                principalTable: "HygieneChecklists",
                principalColumn: "ChecklistId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_HygieneChecklists_CafeteriaStaff_AssignedStaffId",
                table: "HygieneChecklists");

            migrationBuilder.DropForeignKey(
                name: "FK_HygieneExecutions_AspNetUsers_RecordedByUserId",
                table: "HygieneExecutions");

            migrationBuilder.DropForeignKey(
                name: "FK_HygieneExecutions_HygieneChecklists_ChecklistId",
                table: "HygieneExecutions");

            migrationBuilder.DropIndex(
                name: "IX_HygieneExecutions_ChecklistId_ExecutionDate",
                table: "HygieneExecutions");

            migrationBuilder.DropIndex(
                name: "IX_HygieneExecutions_RecordedByUserId",
                table: "HygieneExecutions");

            migrationBuilder.DropIndex(
                name: "IX_HygieneChecklists_AssignedStaffId",
                table: "HygieneChecklists");

            migrationBuilder.DropColumn(
                name: "RecordedAt",
                table: "HygieneExecutions");

            migrationBuilder.DropColumn(
                name: "RecordedByUserId",
                table: "HygieneExecutions");

            migrationBuilder.DropColumn(
                name: "Area",
                table: "HygieneChecklists");

            migrationBuilder.DropColumn(
                name: "AssignedStaffId",
                table: "HygieneChecklists");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "HygieneChecklists");

            migrationBuilder.DropColumn(
                name: "Frequency",
                table: "HygieneChecklists");

            migrationBuilder.RenameColumn(
                name: "ChecklistId",
                table: "HygieneExecutions",
                newName: "HygieneChecklistId");

            migrationBuilder.RenameColumn(
                name: "ExecutionId",
                table: "HygieneExecutions",
                newName: "HygieneExecutionId");

            migrationBuilder.RenameColumn(
                name: "Notes",
                table: "HygieneChecklists",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "Activity",
                table: "HygieneChecklists",
                newName: "TaskName");

            migrationBuilder.RenameColumn(
                name: "ChecklistId",
                table: "HygieneChecklists",
                newName: "HygieneChecklistId");

            migrationBuilder.AddColumn<string>(
                name: "CheckedByUserId",
                table: "HygieneExecutions",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                table: "HygieneChecklists",
                type: "bit",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "bit");

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "HygieneChecklists",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_HygieneExecution_ExecutionDate",
                table: "HygieneExecutions",
                column: "ExecutionDate");

            migrationBuilder.CreateIndex(
                name: "IX_HygieneExecutions_HygieneChecklistId",
                table: "HygieneExecutions",
                column: "HygieneChecklistId");

            migrationBuilder.AddForeignKey(
                name: "FK_HygieneExecution_HygieneChecklist",
                table: "HygieneExecutions",
                column: "HygieneChecklistId",
                principalTable: "HygieneChecklists",
                principalColumn: "HygieneChecklistId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
