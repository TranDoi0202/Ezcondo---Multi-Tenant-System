namespace EzCondo.BackEndServer.Contracts.Staffs
{
	public sealed record StaffListResponse
	(
		int PageNumber,
		int PageSize,
		int TotalCount,
		int TotalPages,
		IReadOnlyCollection<StaffListItemResponse> Items);
}
