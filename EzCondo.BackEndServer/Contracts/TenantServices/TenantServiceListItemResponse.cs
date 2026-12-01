using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.TenantServices
{
	public sealed record TenantServiceListItemResponse
	(
		Guid Id,
		Guid TenantId,
		string Code,
		string Name,
		string? Description,
		decimal Price,
		ServiceKindEnum Kind,
		ServiceStatusEnum Status,
		DateTimeOffset CreatedAt,
		DateTimeOffset? UpdatedAt);
}
