using EzCondo.BackEndServer.Contracts.TenantInvoices;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.TenantInvoices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	[Authorize(Policy = AuthPolicies.TenantScope)]
	[Route("api/tenant/invoices")]
	public class TenantInvoicesController(
		ITenantInvoiceDraftService draftService)
		: ControllerBase
	{
		[Authorize(Policy = AuthPolicies.TenantInvoiceCreate)]
		[HttpPost("apartments/{apartmentId:guid}/draft")]
		[ProducesResponseType<TenantInvoiceDraftResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<TenantInvoiceDraftResponse>> CreateDraft(
			Guid apartmentId,
			[FromBody] CreateTenantInvoiceDraftRequest request,
			CancellationToken cancellationToken)
		{
			var result = await draftService.CreateAsync(
				apartmentId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Created(
					$"/api/tenant/invoices/{result.Value!.Id}",
					result.Value);
			}

			return result.Failure switch
			{
				CreateTenantInvoiceDraftFailure.InvalidIdentity =>
					Unauthorized(CreateProblem(
						401,
						"invalid_tenant_identity",
						"Không xác định được tài khoản hoặc tenant.")),

				CreateTenantInvoiceDraftFailure.StaffRequired =>
					StatusCode(
						403,
						CreateProblem(
							403,
							"staff_required",
							"Chỉ nhân viên đang hoạt động mới được tạo hóa đơn nháp.")),

				CreateTenantInvoiceDraftFailure.ApartmentNotFound =>
					NotFound(CreateProblem(
						404,
						"apartment_not_found",
						"Không tìm thấy căn hộ thuộc tenant hiện tại.")),

				CreateTenantInvoiceDraftFailure.InvalidBillingPeriod =>
					BadRequest(CreateProblem(
						400,
						"invalid_billing_period",
						"BillingPeriod phải là ngày đầu tháng.")),
				CreateTenantInvoiceDraftFailure.PaymentDeadlineInvalid =>
					BadRequest(CreateProblem(
						400,
						"invalid_payment_deadline",
						"Hạn thanh toán phải lớn hơn thời điểm hiện tại.")),

				CreateTenantInvoiceDraftFailure.InvoiceAlreadyExists =>
					Conflict(CreateProblem(
						409,
						"invoice_already_exists",
						"Căn hộ đã có hóa đơn trong kỳ này.")),

				CreateTenantInvoiceDraftFailure.RequiredServiceMissing =>
					Conflict(CreateProblem(
						409,
						"required_service_missing",
						"Tenant chưa cấu hình đầy đủ dịch vụ bắt buộc.")),

				CreateTenantInvoiceDraftFailure.ServicePriceInvalid =>
					Conflict(CreateProblem(
						409,
						"service_price_invalid",
						"Đơn giá dịch vụ không hợp lệ.")),

				CreateTenantInvoiceDraftFailure.UtilityReadingMissing =>
					Conflict(CreateProblem(
						409,
						"utility_reading_missing",
						"Chưa có đủ chỉ số điện hoặc nước trong kỳ.")),

				CreateTenantInvoiceDraftFailure.UtilityReadingInvalid =>
					Conflict(CreateProblem(
						StatusCodes.Status409Conflict,
						"utility_reading_invalid",
						"Chỉ số hiện tại không được nhỏ hơn kỳ trước.")),

				CreateTenantInvoiceDraftFailure.TenantNotOperational =>
					Conflict(CreateProblem(
						409,
						"tenant_not_operational",
						"Tenant hiện không được phép tạo hóa đơn.")),

				CreateTenantInvoiceDraftFailure.VehicleRegistrationInvalid =>
					Conflict(CreateProblem(
						StatusCodes.Status409Conflict,
						"vehicle_registration_invalid",
						"Đăng ký phương tiện không hợp lệ.")),

				_ => Problem(
					statusCode: 500,
					title: "create_tenant_invoice_draft_failed",
					detail: "Không thể tạo hóa đơn nháp.")
			};
		}

		[Authorize(Policy = AuthPolicies.TenantInvoiceUpdate)]
		[HttpPatch("{invoiceId:guid}/draft")]
		[ProducesResponseType<TenantInvoiceDraftResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<TenantInvoiceDraftResponse>> UpdateAsync(
			Guid invoiceId,
			[FromBody] UpdateTenantInvoiceDraftRequest request,
			[FromServices] ITenantInvoiceDraftUpdateService updateService,
			CancellationToken cancellationToken)
		{
			var result = await updateService.UpdateAsync(
				invoiceId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				UpdateTenantInvoiceDraftFailure.InvalidIdentity =>
				Unauthorized(),

				UpdateTenantInvoiceDraftFailure.StaffRequired =>
					StatusCode(
						StatusCodes.Status403Forbidden,
						CreateProblem(
							403,
							"staff_required",
							"Chỉ nhân viên đang hoạt động mới được cập nhật hóa đơn.")),

				UpdateTenantInvoiceDraftFailure.TenantNotOperational =>
					Conflict(CreateProblem(
						409,
						"tenant_not_operational",
						"Tenant hiện không được phép cập nhật hóa đơn.")),

				UpdateTenantInvoiceDraftFailure.InvoiceNotDraft =>
					Conflict(CreateProblem(
						409,
						"invoice_not_draft",
						"Chỉ hóa đơn nháp mới được cập nhật.")),

				UpdateTenantInvoiceDraftFailure.InvoiceNotFound =>
					NotFound(CreateProblem(
					404,
					"invoice_not_found",
					"Không tìm thấy hóa đơn thuộc tenant hiện tại.")),

				UpdateTenantInvoiceDraftFailure.InvalidRequest =>
					BadRequest(CreateProblem(
						400,
						"invalid_request",
						"Dữ liệu cập nhật không hợp lệ.")),

				UpdateTenantInvoiceDraftFailure.InvalidDeadline =>
					BadRequest(CreateProblem(
						400,
						"invalid_payment_deadline",
						"Hạn thanh toán phải lớn hơn thời điểm hiện tại.")),

				UpdateTenantInvoiceDraftFailure.InvalidQuantity =>
					BadRequest(CreateProblem(
						400,
						"invalid_quantity",
						"Số lượng phải lớn hơn 0.")),

				UpdateTenantInvoiceDraftFailure.DetailNotFound =>
					NotFound(CreateProblem(
						404,
						"invoice_detail_not_found",
						"Không tìm thấy dòng hóa đơn.")),

				UpdateTenantInvoiceDraftFailure.ConcurrencyConflict =>
					Conflict(CreateProblem(
						409,
						"invoice_concurrency_conflict",
						"Hóa đơn đã được cập nhật bởi người khác. hãy tải lại dữ liệu.")),

				_ => Problem(
					statusCode: 500,
					title: "update_tenant_invoice_draft_failed",
					detail: "Không thể cập nhật hóa đơn nháp.")
			};
		}

		[Authorize(Policy = AuthPolicies.TenantInvoiceIssue)]
		[HttpPost("{invoiceId:guid}/publish")]
		[ProducesResponseType<TenantInvoicePublishedResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<TenantInvoicePublishedResponse>> Publish(
			Guid invoiceId,
			[FromBody] PublishTenantInvoiceRequest request,
			[FromServices] ITenantInvoicePublishService publishService,
			CancellationToken cancellationToken)
		{
			ArgumentNullException.ThrowIfNull(request);

			var result = await publishService.PublishAsync(
				invoiceId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				PublishTenantInvoiceFailure.InvalidIdentity =>
					Unauthorized(),

				PublishTenantInvoiceFailure.StaffRequired =>
					StatusCode(
						StatusCodes.Status403Forbidden,
						CreateProblem(
							403,
							"staff_required",
							"chỉ nhân viên đang hoạt động mới được phát hành hóa đơn.")),

				PublishTenantInvoiceFailure.TenantOperational =>
					Conflict(CreateProblem(
						409,
						"tenant_not_operational",
						"Tenant hiện không được phát hành hóa đơn.")),

				PublishTenantInvoiceFailure.InvoiceNotFound =>
					NotFound(CreateProblem(
						404,
						"invoice_not_found",
						"Không tìm thấy hóa đơn.")),

				PublishTenantInvoiceFailure.InvoiceNotDraft =>
					Conflict(CreateProblem(
						409,
						"invoice_not_draft",
						"Chỉ hóa đơn nháp mới được phát hành.")),

				PublishTenantInvoiceFailure.InvalidInvoice =>
					Conflict(CreateProblem(
						409,
						"invoice_invalid",
						"Dữ liệu hóa đơn không hợp lệ.")),

				PublishTenantInvoiceFailure.InvalidPaymentDeadline =>
					BadRequest(CreateProblem(
						400,
						"invalid_payment_deadline",
						"Hạn thanh toán phải lớn hơn thời điểm hiện tại.")),

				PublishTenantInvoiceFailure.ConcurrencyConflict =>
					Conflict(CreateProblem(
						409,
						"invoice_concurrency_conflict",
						"Hóa đơn đã được xử lý bởi người khác.")),

				PublishTenantInvoiceFailure.InvalidRequest =>
					BadRequest(CreateProblem(
						400,
						"invalid_request",
						"ExpectedUpdatedAt là bắt buộc.")),

				_ => Problem(
					statusCode: 500,
					title: "publish_tenant_invoice_failed",
					detail: "Không thể phát hành hóa đơn.")
			};


		}

		private static ProblemDetails CreateProblem(
			int status, 
			string title, 
			string detail)
		{
			return new ProblemDetails
			{
				Status = status,
				Title = title,
				Detail = detail
			}; 
		}
	}
}
