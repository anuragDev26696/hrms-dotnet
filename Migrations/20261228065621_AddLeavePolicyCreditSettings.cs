using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EmployeeManagement.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddLeavePolicyCreditSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CreditFrequency",
                table: "LeavePolicies",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "CreditTiming",
                table: "LeavePolicies",
                type: "integer",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.CreateTable(
                name: "LeaveBalanceCredits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LeaveBalanceId = table.Column<int>(type: "integer", nullable: false),
                    LeavePolicyId = table.Column<int>(type: "integer", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    CreditedDays = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    CreditedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Remarks = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveBalanceCredits", x => x.Id);
                    table.CheckConstraint("CK_LeaveBalanceCredits_CreditedDays", "\"CreditedDays\" > 0");
                    table.CheckConstraint("CK_LeaveBalanceCredits_Month", "\"Month\" BETWEEN 0 AND 12");
                    table.ForeignKey(
                        name: "FK_LeaveBalanceCredits_LeaveBalance_LeaveBalanceId",
                        column: x => x.LeaveBalanceId,
                        principalTable: "LeaveBalance",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LeaveBalanceCredits_LeavePolicies_LeavePolicyId",
                        column: x => x.LeavePolicyId,
                        principalTable: "LeavePolicies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveBalanceCredits_LeaveBalanceId_Year_Month",
                table: "LeaveBalanceCredits",
                columns: new[] { "LeaveBalanceId", "Year", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeaveBalanceCredits_LeavePolicyId",
                table: "LeaveBalanceCredits",
                column: "LeavePolicyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LeaveBalanceCredits");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LeavePolicies_AnnualAllocation",
                table: "LeavePolicies");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LeavePolicies_CarryForward",
                table: "LeavePolicies");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LeavePolicies_MaxCarryForwardDays",
                table: "LeavePolicies");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LeavePolicies_Year",
                table: "LeavePolicies");

            migrationBuilder.DropColumn(
                name: "CreditFrequency",
                table: "LeavePolicies");

            migrationBuilder.DropColumn(
                name: "CreditTiming",
                table: "LeavePolicies");
        }
    }
}
