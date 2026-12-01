using EzCondo.BackEndServer.Contracts.TenantInvoices;

namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public sealed record UpdateTenantInvoiceDraftResult(
		TenantInvoiceDraftResponse? Value,
		UpdateTenantInvoiceDraftFailure Failure)
	{
		public bool IsSuccess =>
			Failure == UpdateTenantInvoiceDraftFailure.None &&
			Value is not null;

		public static UpdateTenantInvoiceDraftResult Success(
			TenantInvoiceDraftResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				UpdateTenantInvoiceDraftFailure.None);
		}

		public static UpdateTenantInvoiceDraftResult Failed(
			UpdateTenantInvoiceDraftFailure failure)
		{
			if(failure == UpdateTenantInvoiceDraftFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(Failure));
			}

			return new(null, failure);
		}
	}
}
