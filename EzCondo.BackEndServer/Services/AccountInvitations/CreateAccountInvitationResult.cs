using EzCondo.BackEndServer.Contracts.AccountInvitations;

namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public sealed record CreateAccountInvitationResult(
		AccountInvitationResponse? Value,
		CreateAccountInvitationFailure Failure)
	{
		public bool IsSuccess =>
			Failure == CreateAccountInvitationFailure.None &&
			Value is not null;

		public static CreateAccountInvitationResult Success(
			AccountInvitationResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				CreateAccountInvitationFailure.None);
		}

		public static CreateAccountInvitationResult Failed(
			CreateAccountInvitationFailure failure)
		{
			if(failure == CreateAccountInvitationFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
