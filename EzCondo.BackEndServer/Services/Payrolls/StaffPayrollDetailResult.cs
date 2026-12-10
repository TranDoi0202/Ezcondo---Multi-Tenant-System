using EzCondo.BackEndServer.Contracts.Payrolls;

namespace EzCondo.BackEndServer.Services.Payrolls;

public sealed record StaffPayrollDetailResult(
	OwnPayrollDetailResponse? Value,
	StaffPayrollDetailFailure Failure)
{
	public bool IsSuccess =>
		Failure == StaffPayrollDetailFailure.None &&
		Value is not null;

	public static StaffPayrollDetailResult Success(
		OwnPayrollDetailResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(value, StaffPayrollDetailFailure.None);
	}

	public static StaffPayrollDetailResult Failed(
		StaffPayrollDetailFailure failure)
	{
		if (failure == StaffPayrollDetailFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.",
				nameof(failure));
		}

		return new(null, failure);
	}
}
