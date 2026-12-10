using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.AccountInvitations
{
	public class CreateTenantResidentRequest
	{
		[Required]
		[EmailAddress]
		[StringLength(256)]
		public string Email { get; set; } = string.Empty;

		[Required]
		[StringLength(200, MinimumLength = 2)]
		public string FullName { get; set; } = string.Empty;

		[StringLength(50)]
		public string? CitizenId { get; set; }

		[Phone]
		[StringLength(30)]
		public string? PhoneNumber { get; set; }

		[DataType(DataType.Date)]
		public DateOnly? DateOfBirth { get; set; }
	}
}
