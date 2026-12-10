using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantOperationsDashboardSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "operations_dashboard_snapshots",
                schema: "tenant",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    snapshot_key = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    period_year = table.Column<int>(type: "integer", nullable: false),
                    period_quarter = table.Column<int>(type: "integer", nullable: false),
                    period_from = table.Column<DateOnly>(type: "date", nullable: false),
                    period_to = table.Column<DateOnly>(type: "date", nullable: false),
                    data_through = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    payload_json = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'{}'::jsonb"),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_operations_dashboard_snapshots", x => x.id);
                    table.ForeignKey(
                        name: "FK_operations_dashboard_snapshots_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "platform",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_operations_dashboard_snapshot_data_through",
                schema: "tenant",
                table: "operations_dashboard_snapshots",
                column: "data_through");

            migrationBuilder.CreateIndex(
                name: "ux_operations_dashboard_snapshot_tenant_key",
                schema: "tenant",
                table: "operations_dashboard_snapshots",
                columns: new[] { "tenant_id", "snapshot_key" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "operations_dashboard_snapshots",
                schema: "tenant");
        }
    }
}
