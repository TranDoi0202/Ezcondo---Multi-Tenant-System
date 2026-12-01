namespace EzCondo.BackEndServer.Contracts.Staffs
{
	public sealed record StaffSearchResponse
	(
		int PageNumber,
		int PageSize,
		int TotalCount,
		int TotalPages,
		IReadOnlyCollection<StaffSearchItemResponse> Items
		);
}
