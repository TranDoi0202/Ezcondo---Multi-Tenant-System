using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.ResidentInvoices;

public sealed class ResidentInvoiceListRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Status { get; set; }
    public DateOnly? FromPeriod { get; set; }
    public DateOnly? ToPeriod { get; set; }
    public Guid? ApartmentId { get; set; }
    public string? Sort { get; set; }
}

public sealed record ResidentInvoiceListResponse(int Page, int PageSize, int TotalCount, int TotalPages, IReadOnlyCollection<ResidentInvoiceListItemResponse> Items);
public sealed record ResidentInvoiceListItemResponse(Guid InvoiceId, string InvoiceNo, Guid ApartmentId, string ApartmentNo, DateOnly BillingPeriod, DateTimeOffset? PublishedAt, DateTimeOffset PaymentDeadlineAt, decimal TotalAmount, TenantInvoiceStatus Status, bool IsOverdue, bool CanPay, ResidentInvoicePaymentAttemptResponse? LastPaymentAttempt);
public sealed record ResidentInvoicePaymentAttemptResponse(InvoicePaymentAttemptStatus Status, DateTimeOffset CreatedAt);
public sealed record ResidentInvoiceDetailResponse(Guid InvoiceId, string InvoiceNo, Guid ApartmentId, string ApartmentNo, DateOnly BillingPeriod, DateTimeOffset? PublishedAt, DateTimeOffset PaymentDeadlineAt, decimal TotalAmount, TenantInvoiceStatus Status, string? Note, bool IsOverdue, bool CanPay, ResidentInvoicePaymentAttemptResponse? LastPaymentAttempt, IReadOnlyCollection<ResidentInvoiceLineResponse> Details);
public sealed record ResidentInvoiceLineResponse(Guid Id, Guid ServiceId, string ServiceCode, string ServiceName, decimal Quantity, decimal UnitPrice, decimal Amount, string? Description);