using EzCondo.BackEndServer.Contracts.Payrolls;

namespace EzCondo.BackEndServer.Services.Payrolls;

public sealed record PayrollApproveResult
(
	PayrollApprovedResponse? Value,
	PayrollApproveFailure Failure)
{
	public bool IsSuccess =>
		Failure == PayrollApproveFailure.None &&
		Value is not null;

	public static PayrollApproveResult Success(
		PayrollApprovedResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(
			value,
			PayrollApproveFailure.None);
	}

	public static PayrollApproveResult Failed(
		PayrollApproveFailure failure)
	{
		if (failure == PayrollApproveFailure.None)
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