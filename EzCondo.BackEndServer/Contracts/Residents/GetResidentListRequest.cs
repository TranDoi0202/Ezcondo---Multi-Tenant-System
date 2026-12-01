using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Residents
{
	public sealed class GetResidentListRequest
	{
		[Range(1, int.MaxValue)]
		public int PageNumber { get; set; } = 1;

		[Range(1, 100)]
		public int PageSize { get; set; } = 20;

		[StringLength(50)]
		public string? AprtmentNo { get; set; }

		[StringLength(50)]
		public string? BuildingBlock { get; set; }
	}
}
