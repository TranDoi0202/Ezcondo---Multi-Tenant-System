namespace EzCondo.BackEndServer.Contracts.TenantServices
{
	public sealed record CreateTenantServiceRequest
	(
		string Code,
		string Name,
		string? Description,
		decimal Price);
}
