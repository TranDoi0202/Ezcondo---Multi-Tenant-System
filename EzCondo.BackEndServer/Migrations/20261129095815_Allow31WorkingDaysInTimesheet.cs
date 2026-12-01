using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class Allow31WorkingDaysInTimesheet : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_tenant_staff_time_sheets_standard_working_day_positive",
                schema: "tenant",
                table: "staff_time_sheets");

            migrationBuilder.AddCheckConstraint(
                name: "CK_tenant_staff_time_sheets_standard_working_day_positive",
                schema: "tenant",
                table: "staff_time_sheets",
                sql: "standard_working_day >= 0 AND standard_working_day <= 31");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_tenant_staff_time_sheets_standard_working_day_positive",
                schema: "tenant",
                table: "staff_time_sheets");

            migrationBuilder.AddCheckConstraint(
                name: "CK_tenant_staff_time_sheets_standard_working_day_positive",
                schema: "tenant",
                table: "staff_time_sheets",
                sql: "standard_working_day >= 0 AND standard_working_day <= 30");
        }
    }
}
