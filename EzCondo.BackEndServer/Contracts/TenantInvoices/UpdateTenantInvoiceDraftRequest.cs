using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.TenantInvoices
{
	public sealed class UpdateTenantInvoiceDraftRequest
	{
		public DateTimeOffset? ExpectedUpdatedAt { get; set; }
		public DateTimeOffset? PaymentDeadlineAt { get; set; }
		[MaxLength(100)]
		public string? Note { get; set; }
		public bool ClearNote { get; set; }
		[Required]
		[MaxLength(500)]
		public string Reason { get; set; } = string.Empty;
		public IReadOnlyCollection<UpdateTenantInvoiceDraftLineRequest>? Lines { get; set; }
	}
}
