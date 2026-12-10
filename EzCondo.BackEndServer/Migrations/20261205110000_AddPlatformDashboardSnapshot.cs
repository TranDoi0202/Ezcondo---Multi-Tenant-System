using EzCondo.BackEndServer.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations;

/// <inheritdoc />
[DbContext(typeof(ApplicationDbContext))]
[Migration("20261205110000_AddPlatformDashboardSnapshot")]
public partial class AddPlatformDashboardSnapshot : Migration
{
	/// <inheritdoc />
	protected override void Up(MigrationBuilder migrationBuilder)
	{
		migrationBuilder.CreateTable(
			name: "dashboard_snapshots",
			schema: "platform",
			columns: table => new
			{
				id = table.Column<Guid>(
					type: "uuid",
					nullable: false,
					defaultValueSql: "gen_random_uuid()"),
				snapshot_key = table.Column<string>(
					type: "character varying(80)",
					maxLength: 80,
					nullable: false),
				window_start = table.Column<DateTimeOffset>(
					type: "timestamptz",
					nullable: false),
				window_end = table.Column<DateTimeOffset>(
					type: "timestamptz",
					nullable: false),
				data_through = table.Column<DateTimeOffset>(
					type: "timestamptz",
					nullable: false),
				payload_json = table.Column<string>(
					type: "jsonb",
					nullable: false,
					defaultValueSql: "'{}'::jsonb"),
				created_at = table.Column<DateTimeOffset>(
					type: "timestamp with time zone",
					nullable: false,
					defaultValueSql: "now()"),
				updated_at = table.Column<DateTimeOffset>(
					type: "timestamp with time zone",
					nullable: true,
					defaultValueSql: "now()")
			},
			constraints: table =>
			{
				table.PrimaryKey("PK_dashboard_snapshots", x => x.id);
			});

		migrationBuilder.CreateIndex(
			name: "ux_dashboard_snapshots_key",
			schema: "platform",
			table: "dashboard_snapshots",
			column: "snapshot_key",
			unique: true);

		migrationBuilder.CreateIndex(
			name: "ix_dashboard_snapshots_data_through",
			schema: "platform",
			table: "dashboard_snapshots",
			column: "data_through");
	}

	/// <inheritdoc />
	protected override void Down(MigrationBuilder migrationBuilder)
	{
		migrationBuilder.DropTable(
			name: "dashboard_snapshots",
			schema: "platform");
	}
}
