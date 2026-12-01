using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.TenantInvoices
{
	public sealed class PublishTenantInvoiceRequest
	{
		[Required]
		public DateTimeOffset? ExpectedUpdatedAt { get; set; }
	}
}
