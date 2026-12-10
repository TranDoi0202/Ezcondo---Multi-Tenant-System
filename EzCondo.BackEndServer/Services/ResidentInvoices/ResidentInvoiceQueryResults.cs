using EzCondo.BackEndServer.Contracts.ResidentInvoices;

namespace EzCondo.BackEndServer.Services.ResidentInvoices;

public sealed record ResidentInvoiceListResult(ResidentInvoiceListResponse? Value, ResidentInvoiceQueryFailure Failure)
{
    public bool IsSuccess => Failure == ResidentInvoiceQueryFailure.None && Value is not null;
    public static ResidentInvoiceListResult Success(ResidentInvoiceListResponse value) => new(value, ResidentInvoiceQueryFailure.None);
    public static ResidentInvoiceListResult Failed(ResidentInvoiceQueryFailure failure) => new(null, failure);
}

public sealed record ResidentInvoiceDetailResult(ResidentInvoiceDetailResponse? Value, ResidentInvoiceQueryFailure Failure)
{
    public bool IsSuccess => Failure == ResidentInvoiceQueryFailure.None && Value is not null;
    public static ResidentInvoiceDetailResult Success(ResidentInvoiceDetailResponse value) => new(value, ResidentInvoiceQueryFailure.None);
    public static ResidentInvoiceDetailResult Failed(ResidentInvoiceQueryFailure failure) => new(null, failure);
}