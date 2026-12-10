using EzCondo.BackEndServer.Contracts.Payrolls;

namespace EzCondo.BackEndServer.Services.Payrolls;

public sealed record PayrollListResult
(
	PayrollListResponse? Value,
	PayrollReadFailure Failure)
{
	public bool IsSuccess =>
		Failure == PayrollReadFailure.None &&
		Value is not null;

	public static PayrollListResult Success(
		PayrollListResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(
			value,
			PayrollReadFailure.None);
	}

	public static PayrollListResult Failed(
		PayrollReadFailure failure)
	{
		if (failure == PayrollReadFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.",
				nameof(failure));
		}

		return new(
			null,
			failure);
	}
}