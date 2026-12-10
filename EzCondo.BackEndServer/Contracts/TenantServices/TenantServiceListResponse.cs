namespace EzCondo.BackEndServer.Contracts.TenantServices
{
	public sealed record TenantServiceListResponse
	(
		IReadOnlyList<TenantServiceListItemResponse> Items);
}
