using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.TenantInvoices
{
	public sealed class UpdateTenantInvoiceDraftLineRequest
	{
		[Required]
		public Guid DetailId { get; set; }
		public decimal? Quantity { get; set; }
		[MaxLength(1000)]
		public string? Description { get; set; }
	}
}
