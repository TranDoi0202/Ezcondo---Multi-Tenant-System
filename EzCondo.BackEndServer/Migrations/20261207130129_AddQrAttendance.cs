using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
    /// <inheritdoc />
    public partial class AddQrAttendance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "attendance_qr_sessions",
                schema: "tenant",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by_manager_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    business_date = table.Column<DateOnly>(type: "date", nullable: false),
                    issued_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attendance_qr_sessions", x => x.id);
                    table.ForeignKey(
                        name: "FK_attendance_qr_sessions_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "platform",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "staff_attendance_records",
                schema: "tenant",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attendance_qr_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attendance_date = table.Column<DateOnly>(type: "date", nullable: false),
                    check_in_at = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    source = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    client_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_staff_attendance_records", x => x.id);
                    table.ForeignKey(
                        name: "FK_staff_attendance_records_attendance_qr_sessions_attendance_~",
                        column: x => x.attendance_qr_session_id,
                        principalSchema: "tenant",
                        principalTable: "attendance_qr_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_staff_attendance_records_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "platform",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_staff_attendance_records_users_staff_id",
                        column: x => x.staff_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_attendance_qr_sessions_tenant_id_business_date_expires_at",
                schema: "tenant",
                table: "attendance_qr_sessions",
                columns: new[] { "tenant_id", "business_date", "expires_at" });

            migrationBuilder.CreateIndex(
                name: "IX_attendance_qr_sessions_token_hash",
                schema: "tenant",
                table: "attendance_qr_sessions",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_staff_attendance_records_attendance_qr_session_id",
                schema: "tenant",
                table: "staff_attendance_records",
                column: "attendance_qr_session_id");

            migrationBuilder.CreateIndex(
                name: "IX_staff_attendance_records_staff_id",
                schema: "tenant",
                table: "staff_attendance_records",
                column: "staff_id");

            migrationBuilder.CreateIndex(
                name: "IX_staff_attendance_records_tenant_id_attendance_date",
                schema: "tenant",
                table: "staff_attendance_records",
                columns: new[] { "tenant_id", "attendance_date" });

            migrationBuilder.CreateIndex(
                name: "IX_staff_attendance_records_tenant_id_staff_id_attendance_date",
                schema: "tenant",
                table: "staff_attendance_records",
                columns: new[] { "tenant_id", "staff_id", "attendance_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_staff_attendance_records_tenant_id_staff_id_client_request_~",
                schema: "tenant",
                table: "staff_attendance_records",
                columns: new[] { "tenant_id", "staff_id", "client_request_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "staff_attendance_records",
                schema: "tenant");

            migrationBuilder.DropTable(
                name: "attendance_qr_sessions",
                schema: "tenant");
        }
    }
}
