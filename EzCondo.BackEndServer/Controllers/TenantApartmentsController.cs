using EzCondo.BackEndServer.Contracts.Apartments;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.Apartments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	[Authorize(Policy =AuthPolicies.TenantScope)]
	[Route("api/tenant/apartments")]
	public sealed class TenantApartmentsController(
		IApartmentQueryService apartmentQueryService,
		IApartmentUpdateService apartmentUpdateService,
		IApartmentStatusService apartmentStatusService)
		: ControllerBase
	{
		[HttpGet]
		[Authorize(Policy = AuthPolicies.TenantApartmentRead)]
		[ProducesResponseType<ApartmentSearchResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<ApartmentSearchResponse>> Search(
			[FromQuery] SearchApartmentsRequest request,
			CancellationToken cancellationToken)
		{
			var result = await apartmentQueryService.SearchAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				SearchApartmentsFailure.InvalidIdentity =>
					Unauthorized(CreateProblem(
						401,
						"invalid_tenant_identity",
						"Không xác định được tài khoản hoặc tenant.")),

				SearchApartmentsFailure.TenantNotOperational =>
					Conflict(CreateProblem(
						409,
						"tenant_not_operational",
						"Tenant hiện không được phép tra cứu căn hộ.")),

				_ => Problem(
					statusCode: 500,
					title: "search_apartment_failed",
					detail: "Không thể tra cứu thông tin căn hộ.")
			};
		}

		[HttpPatch("{apartmentId:guid}")]
		[Authorize(Policy = AuthPolicies.TenantApartmentUpdate)]
		[ProducesResponseType<ApartmentUpdateResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<ApartmentUpdateResponse>> Update(
			Guid apartmentId,
			[FromBody] UpdateApartmentRequest request,
			CancellationToken cancellationToken)
		{
			var result = await apartmentUpdateService.UpdateAsync(
				apartmentId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				UpdateApartmentFailure.InvalidIdentity =>
					Unauthorized(CreateProblem(
						401,
						"invalid_tenant_identity",
						"Không xác định được tài khoản hoặc tenant.")),

				UpdateApartmentFailure.TenantNotOperational =>
					Conflict(CreateProblem(
						409,
						"tenant_not_operation",
						"Tenant hiện không được phép cập nhật căn hộ.")),

				UpdateApartmentFailure.ApartmentNotFound =>
					NotFound(CreateProblem(
						404,
						"apartment_not_found",
						"Không tìm thấy căn hộ thuộc tenant hiện tại.")),

				UpdateApartmentFailure.ResidentNotFound or
				UpdateApartmentFailure.ResidentNotActive =>
					BadRequest(CreateProblem(
						400,
						"invalid_request",
						"Cư dân không hợp lệ hợc không thuộc tenant hiện tại.")),

				UpdateApartmentFailure.ConcurrencyConflict =>
					Conflict(CreateProblem(
						409,
						"apartment_concurrency_conflict",
						"Căn hộ đã được cập nhật bởi người khác.")),

				UpdateApartmentFailure.InvalidRequest =>
					BadRequest(CreateProblem(
						400,
						"invalid_apartment_update",
						"Dữ liệu cập nhật không hợp lệ.")),

				_ => Problem(
					statusCode: 500,
					title: "update_apartment_failed",
					detail: "Không thể cập nhật thông tin căn hộ.")
			};
		}

		[HttpPatch("{apartmentId:guid}/status")]
		[Authorize(Policy =AuthPolicies.TenantApartmentStatusUpdate)]
		public async Task<ActionResult<ApartmentStatusResponse>> UpdateStatus(
			Guid apartmentId,
			[FromBody] UpdateApartmentStatusRequest request,
			CancellationToken cancellationToken)
		{
			var result = await apartmentStatusService.UpdateAsync(
				apartmentId,
				request,
				cancellationToken);

			if(result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				UpdateApartmentStatusFailure.InvalidIdentity =>
					Unauthorized(),

				UpdateApartmentStatusFailure.TenantNotOperational =>
					Conflict(),

				UpdateApartmentStatusFailure.ApartmentNotFound =>
					NotFound(),

				UpdateApartmentStatusFailure.ApartmentHasResident or
				UpdateApartmentStatusFailure.OccupiedMustBeSetByContract =>
				Conflict(),

				UpdateApartmentStatusFailure.ConcurrencyConflict =>
					Conflict(),

				_ => BadRequest()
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
