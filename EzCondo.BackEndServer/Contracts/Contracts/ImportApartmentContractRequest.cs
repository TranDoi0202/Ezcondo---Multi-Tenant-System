using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Contracts
{
	public sealed class ImportApartmentContractRequest
	{
		[Required]
		public DateTimeOffset? StartsAt { get; set; }
		[Required]
		public DateTimeOffset? EndsAt { get; set; }
		[Required]
		public IFormFile? File { get; set; }
	}
}
