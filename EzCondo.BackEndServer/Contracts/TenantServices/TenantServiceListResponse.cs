namespace EzCondo.BackEndServer.Contracts.TenantServices
{
	public sealed record TenantServiceListResponse
	(
		IReadOnlyList<TenantServiceListItemResponse> Items,
		int Page,
		int PageSize,
		int TotalCount,
		int TotalPages);
}
