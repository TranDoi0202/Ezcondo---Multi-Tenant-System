using EzCondo.BackEndServer.Contracts.SubscriptionInvoices;

namespace EzCondo.BackEndServer.Services.SubscriptionInvoices;

public sealed record GetSubscriptionPaymentStatusResult(
	SubscriptionPaymentStatusResponse? Value,
	GetSubscriptionPaymentStatusFailure Failure)
{
	public bool IsSuccess =>
		Failure == GetSubscriptionPaymentStatusFailure.None &&
		Value is not null;

	public static GetSubscriptionPaymentStatusResult Success(
		SubscriptionPaymentStatusResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);

		return new(
			value,
			GetSubscriptionPaymentStatusFailure.None);
	}

	public static GetSubscriptionPaymentStatusResult Failed(
		GetSubscriptionPaymentStatusFailure failure)
	{
		if(failure == GetSubscriptionPaymentStatusFailure.None)
		{
			throw new ArgumentException(
				"Kết quả thất bại phải có nguyên nhân.",
				nameof(failure));
		}

		return new(null, failure);
	}
}
