using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EmployeeManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddShiftAssignmentHistoryAndUpdateShiftChangeWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ShiftAssignmentHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ShiftAssignmentId = table.Column<int>(type: "integer", nullable: false),
                    EmployeeId = table.Column<int>(type: "integer", nullable: false),
                    PreviousShiftId = table.Column<int>(type: "integer", nullable: true),
                    NewShiftId = table.Column<int>(type: "integer", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    PreviousEffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    NewEffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    Source = table.Column<int>(type: "integer", nullable: false),
                    ShiftChangeRequestId = table.Column<int>(type: "integer", nullable: true),
                    Remarks = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ChangedBy = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShiftAssignmentHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShiftAssignmentHistories_EmployeeShiftAssignments_ShiftAssi~",
                        column: x => x.ShiftAssignmentId,
                        principalTable: "EmployeeShiftAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShiftAssignmentHistories_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShiftAssignmentHistories_ShiftChangeRequests_ShiftChangeReq~",
                        column: x => x.ShiftChangeRequestId,
                        principalTable: "ShiftChangeRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShiftAssignmentHistories_Shifts_NewShiftId",
                        column: x => x.NewShiftId,
                        principalTable: "Shifts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShiftAssignmentHistories_Shifts_PreviousShiftId",
                        column: x => x.PreviousShiftId,
                        principalTable: "Shifts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ShiftChangeRequests_EmployeeId",
                table: "ShiftChangeRequests",
                column: "EmployeeId",
                unique: true,
                filter: "\"Status\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftAssignmentHistories_EmployeeId_ChangedAt",
                table: "ShiftAssignmentHistories",
                columns: new[] { "EmployeeId", "ChangedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ShiftAssignmentHistories_NewShiftId",
                table: "ShiftAssignmentHistories",
                column: "NewShiftId");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftAssignmentHistories_PreviousShiftId",
                table: "ShiftAssignmentHistories",
                column: "PreviousShiftId");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftAssignmentHistories_ShiftAssignmentId",
                table: "ShiftAssignmentHistories",
                column: "ShiftAssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftAssignmentHistories_ShiftChangeRequestId",
                table: "ShiftAssignmentHistories",
                column: "ShiftChangeRequestId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShiftAssignmentHistories");

            migrationBuilder.DropIndex(
                name: "IX_ShiftChangeRequests_EmployeeId",
                table: "ShiftChangeRequests");
        }
    }
}
