namespace EzCondo.BackEndServer.Contracts.Residents
{
	public sealed record ResidentListResponse
	(
		int PageNumber,
		int PageSize,
		int TotalCount,
		int TotalPages,
		IReadOnlyCollection<ResidentListItemResponse> Items);
}
