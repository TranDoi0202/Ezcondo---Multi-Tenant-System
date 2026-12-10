using EzCondo.BackEndServer.Contracts.ResidentInvoices;

namespace EzCondo.BackEndServer.Services.ResidentInvoices;

public interface IResidentInvoiceQueryService
{
    Task<ResidentInvoiceListResult> GetListAsync(ResidentInvoiceListRequest request, CancellationToken cancellationToken = default);
    Task<ResidentInvoiceDetailResult> GetDetailAsync(Guid invoiceId, CancellationToken cancellationToken = default);
}