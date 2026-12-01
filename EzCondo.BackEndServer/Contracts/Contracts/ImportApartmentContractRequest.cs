using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Contracts
{
	public sealed class ImportApartmentContractRequest
	{
		[Required]
		[MaxLength(80)]
		public string ContractNo { get; set; } = string.Empty;
		[Required]
		public DateTimeOffset? StartsAt { get; set; }
		[Required]
		public DateTimeOffset? EndsAt { get; set; }
		public Guid? ResidentId { get; set; }
		[Required]
		public IFormFile? File { get; set; }
	}
}
