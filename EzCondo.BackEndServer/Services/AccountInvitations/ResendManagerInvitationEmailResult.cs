using EzCondo.BackEndServer.Contracts.Managers;

namespace EzCondo.BackEndServer.Services.AccountInvitations;

public sealed record ResendManagerInvitationEmailResult(
	ResendManagerInvitationEmailResponse? Value,
	ResendManagerInvitationEmailFailure Failure)
{
	public bool IsSuccess =>
		Failure == ResendManagerInvitationEmailFailure.None &&
		Value is not null;

	public static ResendManagerInvitationEmailResult Success(
		ResendManagerInvitationEmailResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(
			value,
			ResendManagerInvitationEmailFailure.None);
	}

	public static ResendManagerInvitationEmailResult Failed(
		ResendManagerInvitationEmailFailure failure)
	{
		if (failure == ResendManagerInvitationEmailFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.",
				nameof(failure));
		}

		return new(null, failure);
	}
}