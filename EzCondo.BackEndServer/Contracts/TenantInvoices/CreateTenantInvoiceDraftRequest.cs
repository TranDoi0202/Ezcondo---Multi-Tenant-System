using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.TenantInvoices
{
	public sealed class CreateTenantInvoiceDraftRequest
	{
		public DateOnly BillingPeriod { get; set; }
		public DateTimeOffset PaymentDeadlineAt { get; set; }
		[MaxLength(1000)]
		public string? Note { get; set; }
	}
}
