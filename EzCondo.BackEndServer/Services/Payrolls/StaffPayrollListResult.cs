using EzCondo.BackEndServer.Contracts.Payrolls;

namespace EzCondo.BackEndServer.Services.Payrolls;

public sealed record StaffPayrollListResult(
	OwnPayrollListResponse? Value,
	StaffPayrollListFailure Failure)
{
	public bool IsSuccess =>
		Failure == StaffPayrollListFailure.None &&
		Value is not null;

	public static StaffPayrollListResult Success(
		OwnPayrollListResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(value, StaffPayrollListFailure.None);
	}

	public static StaffPayrollListResult Failed(
		StaffPayrollListFailure failure)
	{
		if (failure == StaffPayrollListFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.",
				nameof(failure));
		}

		return new(null, failure);
	}
}
