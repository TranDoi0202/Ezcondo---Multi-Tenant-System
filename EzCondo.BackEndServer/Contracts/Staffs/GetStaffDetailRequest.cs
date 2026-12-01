using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Staffs
{
	public sealed class GetStaffDetailRequest
	{
		[Range(1, 100_000)]
		public int PayrollPageNumber { get; set; } = 1;

		[Range(1, 100)]
		public int PayrollPageSize { get; set; } = 20;
	}
}
