using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollEmployeeConfirmation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "employee_confirmed_at",
                schema: "tenant",
                table: "payroll_details",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "employee_confirmed_by",
                schema: "tenant",
                table: "payroll_details",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "employee_confirmed_at",
                schema: "tenant",
                table: "payroll_details");

            migrationBuilder.DropColumn(
                name: "employee_confirmed_by",
                schema: "tenant",
                table: "payroll_details");
        }
    }
}
