using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;

namespace EzCondo.BackEndServer.Data.Entities.SchemaTenant
{
	public sealed class InvoiceEditHistory
	{
		public Guid Id { get; set; }

		public Guid TenantId { get; set; }

		public Guid InvoiceId { get; set; }

		public Guid EditedByStaff { get; set; }

		public string Reason { get; set; } = null!;

		public string ChangedFieldsJson { get; set; } = "[]";

		public string BeforeValuesJson { get; set; } = "{}";

		public string AfterValuesJson { get; set; } = "{}";

		public DateTimeOffset CreatedAt { get; set; }

		public Tenant Tenant { get; set; } = null!;

		public Invoice Invoice { get; set; } = null!;

		public User Staff { get; set; } = null!;

	}
}
