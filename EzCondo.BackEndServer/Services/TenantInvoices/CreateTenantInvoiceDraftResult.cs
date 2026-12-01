using EzCondo.BackEndServer.Contracts.TenantInvoices;

namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public sealed record CreateTenantInvoiceDraftResult(
		TenantInvoiceDraftResponse? Value,
		CreateTenantInvoiceDraftFailure Failure)
	{
		public bool IsSuccess =>
			Failure == CreateTenantInvoiceDraftFailure.None &&
			Value is not null;

		public static CreateTenantInvoiceDraftResult Success(
			TenantInvoiceDraftResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				CreateTenantInvoiceDraftFailure.None);
		}

		public static CreateTenantInvoiceDraftResult Failed(
			CreateTenantInvoiceDraftFailure failure)
		{
			if(failure == CreateTenantInvoiceDraftFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
