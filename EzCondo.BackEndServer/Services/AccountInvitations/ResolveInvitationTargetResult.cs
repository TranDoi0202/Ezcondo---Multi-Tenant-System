namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public sealed record ResolveInvitationTargetResult(
		InvitationTargetResolution? Value,
		CreateAccountInvitationFailure Failure)
	{
		public bool IsSuccess =>
			Failure == CreateAccountInvitationFailure.None &&
			Value is not null;

		public static ResolveInvitationTargetResult Success(
			InvitationTargetResolution value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				CreateAccountInvitationFailure.None);
		}

		public static ResolveInvitationTargetResult Failed(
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
