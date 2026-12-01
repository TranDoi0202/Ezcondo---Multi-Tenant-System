using EzCondo.BackEndServer.Data.Enums;
using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Complaints
{
	public sealed class GetComplaintListRequest
	{
		[Range(1, 100_000)]
		public int PageNumber { get; set; } = 1;

		[Range(1, 100)]
		public int PageSize { get; set; } = 20;

		public ComplaintStatusEnum? Status { get; set; }
	}
}
