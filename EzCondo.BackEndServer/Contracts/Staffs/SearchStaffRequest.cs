using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Staffs
{
	public sealed class SearchStaffRequest
	{
		[Required]
		[StringLength(100, MinimumLength = 1)]
		public string Query { get; set; } = string.Empty;

		[Range(1, int.MaxValue)]
		public int PageNumber { get; set; } = 1;

		[Range(1, 100)]
		public int PageSize { get; set; } = 20;
	}
}
