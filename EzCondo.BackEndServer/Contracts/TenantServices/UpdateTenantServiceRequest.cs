namespace EzCondo.BackEndServer.Contracts.TenantServices
{
	public sealed record UpdateTenantServiceRequest
	(
		string Name,
		string? Description,
		decimal Price);
}
