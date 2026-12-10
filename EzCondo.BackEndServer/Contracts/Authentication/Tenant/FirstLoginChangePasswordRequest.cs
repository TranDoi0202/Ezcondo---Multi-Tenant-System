using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Authentication.Tenant;

public sealed class FirstLoginChangePasswordRequest
{
	[Required]
	public string CurrentPassword { get; set; } = string.Empty;

	[Required]
	[StringLength(128, MinimumLength = 12)]
	public string NewPassword { get; set; } = string.Empty;

	[Required]
	[Compare(nameof(NewPassword))]
	public string ConfirmPassword { get; set; } = string.Empty;
}
