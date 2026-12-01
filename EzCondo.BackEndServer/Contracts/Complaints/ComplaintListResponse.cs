namespace EzCondo.BackEndServer.Contracts.Complaints
{
	public sealed record ComplaintListResponse
	(
		int PageNumber,
		int PageSize,
		int TotalCount,
		int TotalPages,
		IReadOnlyCollection<ComplaintListItemResponse> Items);
}
