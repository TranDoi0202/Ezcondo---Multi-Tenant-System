namespace EzCondo.Mobile.Contracts.Authentication
{
	public sealed record TenantLoginRequestDto
	(
		string Email,
		string Password);

	public sealed record TenantLoginResponseDto(
		string AccessToken,
		string TokenType,
		DateTimeOffset ExpiresAt,
		Guid UserId,
		string Email,
		string FullName,
		Guid TenantId,
		string TenantSlug,
		IReadOnlyList<string> RoleCodes);
}
