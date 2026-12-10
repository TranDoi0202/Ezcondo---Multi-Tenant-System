using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Managers;

public sealed class CreateManagerProfileRequest
{
	[Required]
	[EmailAddress]
	[StringLength(256)]
	public string Email { get; set; } = string.Empty;

	[Required]
	[StringLength(200, MinimumLength = 2)]
	public string FullName { get; set; } = string.Empty;

	[Phone]
	[StringLength(30)]
	public string? PhoneNumber { get; set; }

	[DataType(DataType.Date)]
	public DateOnly? DateOfBirth { get; set; }

	[StringLength(50)]
	public string? CitizenId { get; set; }

	[StringLength(200)]
	public string? EmploymentContract { get; set; }

	[StringLength(100)]
	public string? BankName { get; set; }

	[StringLength(50)]
	public string? BankAccountNumber { get; set; }
}