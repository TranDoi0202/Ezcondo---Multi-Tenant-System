using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Contracts
{
	public sealed class GetApartmentContractsRequest
	{
		[Range(1, int.MaxValue)]
		public int PageNumber { get; set; } = 1;

		[Range(1, 100)]
		public int PageSize { get; set; } = 50;
	}
}
