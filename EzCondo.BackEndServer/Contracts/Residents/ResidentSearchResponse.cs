namespace EzCondo.BackEndServer.Contracts.Residents
{
	public sealed record ResidentSearchResponse
	(
		int PageNumber,
		int PageSize,
		int TotalCount,
		int TotalPages,
		IReadOnlyCollection<ResidentSearchItemResponse> Items);
}
