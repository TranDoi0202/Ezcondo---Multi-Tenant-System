using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Staffs
{
	public sealed class GetStaffListRequest
	{
		[Range(1, 100_000)]
		public int PageNumber { get; set; } = 1;

		[Range(1, 100)]
		public int PageSize { get; set; } = 20;
	}
}
