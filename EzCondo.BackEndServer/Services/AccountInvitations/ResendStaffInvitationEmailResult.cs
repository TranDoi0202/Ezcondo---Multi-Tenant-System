using EzCondo.BackEndServer.Contracts.Staff;

namespace EzCondo.BackEndServer.Services.AccountInvitations;

public sealed record ResendStaffInvitationEmailResult(
	ResendStaffInvitationEmailResponse? Value,
	ResendStaffInvitationEmailFailure Failure)
{
	public bool IsSuccess =>
		Failure == ResendStaffInvitationEmailFailure.None &&
		Value is not null;

	public static ResendStaffInvitationEmailResult Success(
		ResendStaffInvitationEmailResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(
			value,
			ResendStaffInvitationEmailFailure.None);
	}

	public static ResendStaffInvitationEmailResult Failed(
		ResendStaffInvitationEmailFailure failure)
	{
		if (failure == ResendStaffInvitationEmailFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.",
				nameof(failure));
		}

		return new(null, failure);
	}
}