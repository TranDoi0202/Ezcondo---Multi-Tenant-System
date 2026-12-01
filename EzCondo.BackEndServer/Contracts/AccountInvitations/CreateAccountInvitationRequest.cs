using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.AccountInvitations
{
	public sealed class CreateAccountInvitationRequest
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

		public Guid? ApartmentId { get; set; }

		public Guid? ContractId { get; set; }

		[StringLength(200)]
		public string? EmploymentContract { get; set; }

		[StringLength(100)]
		public string? BankName { get; set; }

		[StringLength(50)]
		public string? BankAccountNumber { get; set; }

		[Range(typeof(decimal), "0.01", "999999999999")]
		public decimal? MonthlyBaseSalary { get; set; }
	}
}
