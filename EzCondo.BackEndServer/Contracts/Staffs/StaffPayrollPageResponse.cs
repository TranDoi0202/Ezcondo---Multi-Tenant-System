namespace EzCondo.BackEndServer.Contracts.Staffs
{
	public sealed record StaffPayrollPageResponse
	(
		int PageNumber,
		int PageSize,
		int TotalCount,
		int TotalPages,
		IReadOnlyCollection<StaffPayrollItemResponse> Items);
}
