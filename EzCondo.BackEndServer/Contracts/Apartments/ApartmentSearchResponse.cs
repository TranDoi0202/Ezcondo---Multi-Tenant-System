namespace EzCondo.BackEndServer.Contracts.Apartments
{
	public sealed record ApartmentSearchResponse
	(
		int PageNumber,
		int PageSize,
		int TotalCount,
		int TotalPages,
		IReadOnlyCollection<ApartmentSearchItemResponse> Items);
}
