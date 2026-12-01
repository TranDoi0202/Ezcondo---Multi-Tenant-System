namespace EzCondo.BackEndServer.Contracts.Contracts
{
	public sealed record ApartmentContractsResponse
	(
		Guid ApartmentId,
		int PageNumber,
		int PageSize,
		int TotalCount,
		int TotalPages,
		IReadOnlyList<ContractListItemResponse> Items);
}
