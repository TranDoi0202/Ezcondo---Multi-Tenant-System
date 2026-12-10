using System.ComponentModel.DataAnnotations;

public sealed record SelectTenantLoginRequest
(
	[Required, EmailAddress]
	string Email,

	[Required]
	string Password,

	[Required]
	Guid TenantId
);