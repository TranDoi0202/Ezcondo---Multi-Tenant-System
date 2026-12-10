using EzCondo.BackEndServer.Contracts.Payrolls;

namespace EzCondo.BackEndServer.Services.Payrolls;

public sealed record StaffPayrollConfirmationResult(
	PayrollDetailConfirmedResponse? Value,
	StaffPayrollConfirmationFailure Failure)
{
	public bool IsSuccess =>
		Failure == StaffPayrollConfirmationFailure.None &&
		Value is not null;

	public static StaffPayrollConfirmationResult Success(
		PayrollDetailConfirmedResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);
		return new(value, StaffPayrollConfirmationFailure.None);
	}

	public static StaffPayrollConfirmationResult Failed(
		StaffPayrollConfirmationFailure failure)
	{
		if (failure == StaffPayrollConfirmationFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.",
				nameof(failure));
		}

		return new(null, failure);
	}
}
