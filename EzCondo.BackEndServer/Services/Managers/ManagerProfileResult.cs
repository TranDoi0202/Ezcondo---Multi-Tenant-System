using EzCondo.BackEndServer.Contracts.Managers;

namespace EzCondo.BackEndServer.Services.AccountInvitations;

public sealed record ManagerProfileResult(
	ManagerProfileResponse? Value,
	ManagerProfileFailure Failure)
{
	public bool IsSuccess =>
		Failure == ManagerProfileFailure.None &&
		Value is not null;

	public static ManagerProfileResult Success(
		ManagerProfileResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(
			value,
			ManagerProfileFailure.None);
	}

	public static ManagerProfileResult Failed(
		ManagerProfileFailure failure)
	{
		if (failure == ManagerProfileFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.",
				nameof(failure));
		}

		return new(null, failure);
	}
}