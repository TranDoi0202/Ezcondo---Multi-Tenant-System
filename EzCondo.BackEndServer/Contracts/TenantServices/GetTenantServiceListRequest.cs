using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.TenantServices
{
	public sealed record GetTenantServiceListRequest
	(
		string? Search,
		ServiceKindEnum? Kind,
		ServiceStatusEnum? Status,
		int Page = 1,
		int PageSize = 20);
}
