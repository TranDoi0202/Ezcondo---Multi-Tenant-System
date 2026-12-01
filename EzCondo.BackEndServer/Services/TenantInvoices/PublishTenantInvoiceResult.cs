using EzCondo.BackEndServer.Contracts.TenantInvoices;

namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public sealed record PublishTenantInvoiceResult(
		TenantInvoicePublishedResponse? Value,
		PublishTenantInvoiceFailure Failure)
	{
		public bool IsSuccess =>
			Failure == PublishTenantInvoiceFailure.None &&
			Value is not null;

		public static PublishTenantInvoiceResult Success(
			TenantInvoicePublishedResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				PublishTenantInvoiceFailure.None);
		}

		public static PublishTenantInvoiceResult Failed(
			PublishTenantInvoiceFailure failure)
		{
			if(failure == PublishTenantInvoiceFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
