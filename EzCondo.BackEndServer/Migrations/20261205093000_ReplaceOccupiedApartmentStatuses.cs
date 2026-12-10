using EzCondo.BackEndServer.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EzCondo.BackEndServer.Migrations
{
	/// <summary>
	/// Replaces the ambiguous occupied state with the two workflow states:
	/// contracted and resident_assigned.
	/// </summary>
	[DbContext(typeof(ApplicationDbContext))]
	[Migration("20261205093000_ReplaceOccupiedApartmentStatuses")]
	public partial class ReplaceOccupiedApartmentStatuses : Migration
	{
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			// Keep existing occupied rows with an assigned resident semantically correct.
			// Rows without a resident remain contracted after the enum value is renamed.
			// PostgreSQL may reject using an enum value added in the same transaction
			// ("unsafe use of new value"). Commit this schema change separately.
			migrationBuilder.Sql("""
				ALTER TYPE tenant.apartment_occupancy_status_enum
				ADD VALUE IF NOT EXISTS 'resident_assigned';
				""", suppressTransaction: true);

			migrationBuilder.Sql("""
				UPDATE tenant.apartments
				SET occupancy_status = 'resident_assigned'::tenant.apartment_occupancy_status_enum
				WHERE occupancy_status = 'occupied'::tenant.apartment_occupancy_status_enum
				  AND apartment_renter IS NOT NULL;

				ALTER TYPE tenant.apartment_occupancy_status_enum
				RENAME VALUE 'occupied' TO 'contracted';
				""");
		}

		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.Sql("""
				UPDATE tenant.apartments
				SET occupancy_status = 'contracted'::tenant.apartment_occupancy_status_enum
				WHERE occupancy_status = 'resident_assigned'::tenant.apartment_occupancy_status_enum;

				ALTER TYPE tenant.apartment_occupancy_status_enum
				RENAME VALUE 'contracted' TO 'occupied';
				""");
		}
	}
}
