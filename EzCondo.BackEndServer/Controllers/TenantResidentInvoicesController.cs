using EzCondo.BackEndServer.Contracts.ResidentInvoices;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.ResidentInvoices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.TenantInvoiceReadOwn)]
[Route("api/tenant/resident/invoices")]
public sealed class TenantResidentInvoicesController(IResidentInvoiceQueryService queryService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<ResidentInvoiceListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ResidentInvoiceListResponse>> GetList([FromQuery] ResidentInvoiceListRequest request, CancellationToken cancellationToken)
    {
        var result = await queryService.GetListAsync(request, cancellationToken);
        if (result.IsSuccess) return Ok(result.Value);
        return result.Failure switch
        {
            ResidentInvoiceQueryFailure.InvalidIdentity => Unauthorized(),
            ResidentInvoiceQueryFailure.NotResident => Forbid(),
            ResidentInvoiceQueryFailure.InvalidRequest => BadRequest(CreateProblem(400, "invalid_invoice_query", "Thông tin bộ lọc hóa đơn không hợp lệ.")),
            ResidentInvoiceQueryFailure.TenantNotOperational => Conflict(CreateProblem(409, "tenant_not_operational", "Chung cư hiện không được phép xem hóa đơn.")),
            _ => Problem(statusCode: 500, title: "resident_invoice_list_failed", detail: "Không thể lấy danh sách hóa đơn.")
        };
    }

    [HttpGet("{invoiceId:guid}")]
    [ProducesResponseType<ResidentInvoiceDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ResidentInvoiceDetailResponse>> GetDetail(Guid invoiceId, CancellationToken cancellationToken)
    {
        var result = await queryService.GetDetailAsync(invoiceId, cancellationToken);
        if (result.IsSuccess) return Ok(result.Value);
        return result.Failure switch
        {
            ResidentInvoiceQueryFailure.InvalidIdentity => Unauthorized(),
            ResidentInvoiceQueryFailure.NotResident => Forbid(),
            ResidentInvoiceQueryFailure.InvalidRequest => BadRequest(CreateProblem(400, "invalid_invoice_id", "Mã hóa đơn không hợp lệ.")),
            ResidentInvoiceQueryFailure.InvoiceNotFound => NotFound(CreateProblem(404, "invoice_not_found", "Không tìm thấy hóa đơn.")),
            ResidentInvoiceQueryFailure.TenantNotOperational => Conflict(CreateProblem(409, "tenant_not_operational", "Chung cư hiện không được phép xem hóa đơn.")),
            _ => Problem(statusCode: 500, title: "resident_invoice_detail_failed", detail: "Không thể lấy chi tiết hóa đơn.")
        };
    }

    private static ProblemDetails CreateProblem(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };
}