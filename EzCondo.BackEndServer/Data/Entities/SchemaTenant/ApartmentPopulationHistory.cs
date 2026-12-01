using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant
{
	public sealed class ApartmentPopulationHistory
	{
		public Guid Id { get; set; }

		public Guid TenantId { get; set; }

		public Guid ApartmentId { get; set; }

		public int PopulationCount { get; set; }

		public int? PreviousPopulationCount { get; set; }

		public DateTimeOffset EffectiveAt { get; set; }

		public Guid RecordedByUserId { get; set; }

		public string? Note { get; set; }

		public DateTimeOffset CreatedAt { get; set; }

		public Tenant Tenant { get; set; } = null!;

		public Apartment Apartment { get; set; } = null!;

		public User RecordedByUser { get; set; } = null!;
	}
}
