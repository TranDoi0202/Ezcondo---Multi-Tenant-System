using EzCondo.BackEndServer.Contracts.TenantServices;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.TenantServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	[Route("api/tenant/services")]
	[Authorize(Policy = AuthPolicies.TenantScope)]
	public sealed class TenantServicesController(
		ITenantServiceManagementService serviceManagementService)
		: ControllerBase
	{
		[HttpPost]
		[Authorize(Policy = AuthPolicies.TenantServiceCreate)]
		[ProducesResponseType<TenantServiceResponse>(StatusCodes.Status201Created)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<TenantServiceResponse>> CreateAsync(
			[FromBody] CreateTenantServiceRequest request,
			CancellationToken cancellationToken)
		{
			var result = await serviceManagementService.CreateAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Created(
					$"/api/tenant/services/{result.Value!.Id}",
					result.Value);
			}

			return result.Failure switch
			{
				CreateTenantServiceFailure.InvalidIdentity =>
					Unauthorized(new ProblemDetails
					{
						Status = StatusCodes.Status401Unauthorized,
						Title = "invalid_tenant_identity",
						Detail = "Không xác định được tài khoản hoặc chung cư."
					}),

				CreateTenantServiceFailure.InvalidCode =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_service_code",
						Detail = "Mã dịch vụ không hợp lệ."
					}),

				CreateTenantServiceFailure.InvalidName =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_service_name",
						Detail = "Tên dịch vụ không hợp lệ."
					}),

				CreateTenantServiceFailure.InvalidDescription =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_service_description",
						Detail = "Mô tả dịch vụ không hợp lệ."
					}),

				CreateTenantServiceFailure.InvalidPrice =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_service_price",
						Detail = "Giá dịch vụ không được nhỏ hơn 0."
					}),

				CreateTenantServiceFailure.FixedChargeNotAllowed =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "fixed_charge_service_not_allowed",
						Detail = "Không được tạo khoản phí cố định bằng chức năng này."
					}),

				CreateTenantServiceFailure.DuplicateCode =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "duplicate_service_code",
						Detail = "Mã dịch vụ đã tồn tại trong chung cư."
					}),

				CreateTenantServiceFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không được phép tạo dịch vụ."
					}),

				CreateTenantServiceFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "create_persistence_failure",
						detail: "Không thể lưu dịch vụ."
					),

				_ =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "create_service_failed",
						detail: "Không thể tạo dịch vụ.")
			};
		}

		[HttpPut("{serviceId:guid}")]
		[Authorize(Policy = AuthPolicies.TenantServiceUpdate)]
		[ProducesResponseType<UpdateTenantServiceResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
		public async Task<ActionResult<UpdateTenantServiceResponse>> UpdateAsync(
			Guid serviceId,
			[FromBody] UpdateTenantServiceRequest request,
			CancellationToken cancellationToken)
		{
			var result = await serviceManagementService.UpdateAsync(
				serviceId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				UpdateTenantServiceFailure.InvalidIdentity =>
					Unauthorized(new ProblemDetails
					{
						Status = StatusCodes.Status401Unauthorized,
						Title = "invalid_tenant_identity",
						Detail = "Không xác định được tài khoản hoặc chung cư."
					}),

				UpdateTenantServiceFailure.ServiceNotFound =>
					NotFound(new ProblemDetails
					{
						Status = StatusCodes.Status404NotFound,
						Title = "service_not_found",
						Detail = "Không tìm thấy dịch vụ."
					}),

				UpdateTenantServiceFailure.InvalidName =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_service_name",
						Detail = "Tên dịch vụ không hợp lệ."
					}),

				UpdateTenantServiceFailure.InvalidDescription =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_service_description",
						Detail = "Mô tả dịch vụ không hợp lệ."
					}),

				UpdateTenantServiceFailure.InvalidPrice =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_service_price",
						Detail = "Giá dịch vụ không được nhỏ hơn 0."
					}),

				UpdateTenantServiceFailure.FixedChargeNotAllowed =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "fixed_charge_service_not_allowed",
						Detail = "Không được cập nhật khoản phí cố định bằng chức năng này."
					}),

				UpdateTenantServiceFailure.TenantNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không được phép cập nhật dịch vụ."
					}),

				UpdateTenantServiceFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "update_persistence_failure",
						detail: "Không thể lưu thay đổi dịch vụ."
					),

				_ =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "update_service_failed",
						detail: "Không thể cập nhật dịch vụ."
					),
			};
		}

		[HttpGet]
		[Authorize(Policy = AuthPolicies.TenantServiceRead)]
		[ProducesResponseType<TenantServiceListResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
		public async Task<ActionResult<TenantServiceListResponse>> GetListAsync(
			[FromQuery] GetTenantServiceListRequest request,
			CancellationToken cancellationToken)
		{
			var result = await serviceManagementService.GetListAsync(
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				GetTenantServiceListFailure.InvalidIdentity =>
					Unauthorized(new ProblemDetails
					{
						Status = StatusCodes.Status401Unauthorized,
						Title = "invalid_tenant_identity",
						Detail = "Không xác định được tài khoản hoặc chung cư."
					}),

				GetTenantServiceListFailure.InvalidSearch =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_service_search",
						Detail = "từ khóa tìm kiếm không hợp lệ."
					}),

				GetTenantServiceListFailure.InvalidFilter =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_service_filter",
						Detail = "Bộ lọc dịch vụ không hợp lệ."
					}),

				GetTenantServiceListFailure.InvalidPaging =>
					BadRequest(new ProblemDetails
					{
						Status = StatusCodes.Status400BadRequest,
						Title = "invalid_service_paging",
						Detail = "Thông tin phân trang không hợp lệ."
					}),

				GetTenantServiceListFailure.TenatNotOperational =>
					Conflict(new ProblemDetails
					{
						Status = StatusCodes.Status409Conflict,
						Title = "tenant_not_operational",
						Detail = "Chung cư hiện không hoạt động."
					}),

				GetTenantServiceListFailure.PersistenceFailure =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "service_list_persistence_failure",
						detail: "Không thể tải danh sách dịch vụ."
					),

				_ =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "service_list_failed",
						detail: "Không thể tải danh sách dịch vụ.")
			};
		}
	}
}
