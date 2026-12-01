using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant
{
	public class Apartment : ISoftDeletableEntity, IAuditableEntity
	{
		public Guid Id { get; set; }

		public decimal AreaM2 { get; set; }

		public string ApartmentNo { get; set; } = null!;

		public int Bedroom { get; set; }

		public string? BuildingBlock { get; set; }

		public int? Floor { get; set; }

		public string? InternalNote { get; set; }

		public DateTimeOffset CreatedAt { get; set; }

		public DateTimeOffset? UpdatedAt { get; set; }

		public bool IsDeleted { get; set; }

		public DateTimeOffset? DeletedAt { get; set; }

		public Guid TenantId { get; set; }

		public Guid? ApartmentRenter { get; set; }

		public Tenant Tenant { get; set; } = null!;

		public User? Resident { get; set; }

		public ICollection<ApartmentEditHistory> EditHistories { get; set; }
			= new List<ApartmentEditHistory>();

		public ICollection<Invoice> Invoices { get; set; }
			= new List<Invoice>();

		public ICollection<Contract> Contracts { get; set; }
			= new List<Contract>();

		public ICollection<ApartmentVehicleRegistration> VehicleRegistrations { get; set; }
			= new List<ApartmentVehicleRegistration>();

		public ICollection<ApartmentUtilityReading> UtilityReadings { get; set; }
			= new List<ApartmentUtilityReading>();
		public ApartmentOccupancyStatusEnum OccupancyStatus { get; set; }
			= ApartmentOccupancyStatusEnum.Available;
	}
}
