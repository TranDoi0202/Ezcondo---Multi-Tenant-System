using EzCondo.BackEndServer.Contracts.SubscriptionInvoices;

namespace EzCondo.BackEndServer.Services.SubscriptionInvoices;

public sealed record GetSubscriptionInvoiceDraftDetailResult(
	GetSubscriptionInvoiceDraftDetailResponse? Value,
	GetSubscriptionInvoiceDraftDetailFailure Failure)
{
	public bool IsSuccess =>
		Failure == GetSubscriptionInvoiceDraftDetailFailure.None &&
		Value is not null;

	public static GetSubscriptionInvoiceDraftDetailResult Success(
		GetSubscriptionInvoiceDraftDetailResponse value) =>
		new(value, GetSubscriptionInvoiceDraftDetailFailure.None);

	public static GetSubscriptionInvoiceDraftDetailResult Failed(
		GetSubscriptionInvoiceDraftDetailFailure failure) =>
		new(null, failure);
}
