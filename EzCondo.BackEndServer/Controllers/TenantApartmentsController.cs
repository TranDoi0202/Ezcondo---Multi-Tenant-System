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
		IApartmentCreateService apartmentCreateService,
		IApartmentListService apartmentListService,
		IApartmentUpdateService apartmentUpdateService,
		IApartmentStatusService apartmentStatusService)
		: ControllerBase
	{
		[HttpPost]
		[Authorize(Policy = AuthPolicies.TenantApartmentCreate)]
		[ProducesResponseType<ApartmentCreateResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
		public async Task<ActionResult<ApartmentCreateResponse>> Create(
			[FromBody] CreateApartmentRequest request,
			CancellationToken cancellationToken)
		{
			var result = await apartmentCreateService.CreateAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return StatusCode(
					StatusCodes.Status201Created,
					result.Value);
			}

			return result.Failure switch
			{
				CreateApartmentFailure.InvalidIdentity =>
					Unauthorized(CreateProblem(
						401,
						"invalid_tenant_identity",
						"Không xác định được tài khoản hoặc tenant.")),

				CreateApartmentFailure.TenantNotOperational or
				CreateApartmentFailure.DuplicateApartmentNumber =>
					Conflict(CreateProblem(
						409,
						result.Failure ==
							CreateApartmentFailure.DuplicateApartmentNumber
								? "duplicate_apartment_number"
								: "tenant_not_operational",
						result.Failure ==
							CreateApartmentFailure.DuplicateApartmentNumber
								? "Số căn hộ đã tồn tại trong chung cư."
								: "Chung cư hiện không được phép tạo căn hộ.")),

				CreateApartmentFailure.InvalidRequest =>
					BadRequest(CreateProblem(
						400,
						"invalid_apartment_request",
						"Thông tin căn hộ không hợp lệ.")),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "create_apartment_failed",
					detail: "Không thể tạo căn hộ.")
			};
		}

		[HttpGet]
		[Authorize(Policy = AuthPolicies.TenantApartmentRead)]
		[ProducesResponseType<ApartmentListResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
		public async Task<ActionResult<ApartmentListResponse>> GetList(
			CancellationToken cancellationToken)
		{
			var result = await apartmentListService.GetListAsync(
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				GetApartmentListFailure.InvalidIdentity =>
					Unauthorized(CreateProblem(
						401,
						"invalid_tenant_identity",
						"Không xác định được tài khoản hoặc tenant.")),

				GetApartmentListFailure.TenantNotOperational =>
					Conflict(CreateProblem(
						409,
						"tenant_not_operational",
						"Tenant hiện không được phép xem danh sách căn hộ.")),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "get_apartment_list_failed",
					detail: "Không thể lấy danh sách căn hộ.")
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
				UpdateApartmentStatusFailure.ContractedOrResidentAssignedMustBeSetByWorkflow =>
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
