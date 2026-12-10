using EzCondo.BackEndServer.Contracts.Staff;

namespace EzCondo.BackEndServer.Services.AccountInvitations;

public sealed record StaffProfileResult(
	StaffProfileResponse? Value,
	StaffProfileFailure Failure)
{
	public bool IsSuccess =>
		Failure == StaffProfileFailure.None &&
		Value is not null;

	public static StaffProfileResult Success(
		StaffProfileResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(
			value,
			StaffProfileFailure.None);
	}

	public static StaffProfileResult Failed(
		StaffProfileFailure failure)
	{
		if (failure == StaffProfileFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.",
				nameof(failure));
		}

		return new(null, failure);
	}
}