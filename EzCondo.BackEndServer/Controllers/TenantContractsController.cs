using EzCondo.BackEndServer.Contracts.Contracts;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EzCondo.BackEndServer.Controllers
{
	[ApiController]
	[Authorize(Policy = AuthPolicies.TenantScope)]
	[Route("api/tenant/apartments/{apartmentId:guid}/contracts")]
	public sealed class TenantContractsController(
		IContractImportService contractImportService,
		IContractQueryService contractQueryService)
		: ControllerBase
	{
		[HttpPost]
		[Authorize(Policy = AuthPolicies.TenantContractImport)]
		[RequestSizeLimit(10 * 1024 * 1024)]
		[ProducesResponseType<ImportedApartmentContractResponse>
			(StatusCodes.Status201Created)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<ImportedApartmentContractResponse>> Import(
			Guid apartmentId,
			[FromForm] ImportApartmentContractRequest request,
			CancellationToken cancellationToken)
		{
			var result = await contractImportService.ImportAsync(
				apartmentId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return CreatedAtAction(
					nameof(Import),
					new { apartmentId },
					result.Value);
			}

			return result.Failure switch
			{
				ImportApartmentContractFailure.InvalidIdentity =>
					Unauthorized(),

				ImportApartmentContractFailure.ApartmentNotFound =>
					NotFound(),

				ImportApartmentContractFailure.ApartmentNotAvailableForContract =>
					Conflict(),

				ImportApartmentContractFailure.ContractNoAlreadyExists or
				ImportApartmentContractFailure.ContractPeriodOverlaps or
				ImportApartmentContractFailure.ConcurrencyConflict =>
					Conflict(),

				ImportApartmentContractFailure.TenantNotOperational =>
					Conflict(),

				ImportApartmentContractFailure.StorageFailed =>
					StatusCode(
						StatusCodes.Status500InternalServerError,
						new ProblemDetails
						{
							Status = StatusCodes.Status500InternalServerError,
							Title = "contract_storage_failed",
							Detail = "Không thể lưu file hợp đồng."
						}),

				_ =>
					BadRequest(new ProblemDetails
					{
						Status = 400,
						Title = "invalid_contract_import",
						Detail = "Dữ liệu import hợp đồng không hợp lệ."
					})
			};
		}

		[HttpGet]
		[Authorize(Policy = AuthPolicies.TenantContractRead)]
		[ProducesResponseType<ApartmentContractsResponse>(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<ActionResult<ApartmentContractsResponse>> GetContracts(
			Guid apartmentId,
			[FromQuery] GetApartmentContractsRequest request,
			CancellationToken cancellationToken)
		{
			var result = await contractQueryService.GetApartmentContractsAsync(
				apartmentId,
				request,
				cancellationToken);

			if (result.IsSuccess)
			{
				return Ok(result.Value);
			}

			return result.Failure switch
			{
				GetApartmentContractsFailure.InvalidIdentity =>
					Unauthorized(),

				GetApartmentContractsFailure.TenantNotOperational =>
					Conflict(),
				GetApartmentContractsFailure.ApartmentNotFound =>
					NotFound(),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "get_contracts_failed",
					detail: "Không thể lấy danh sách hợp đồng.")
			};
		}

		[HttpGet("{contractId:guid}/content")]
		[Authorize(Policy = AuthPolicies.TenantContractRead)]
		[Produces("application/pdf", "image/jpeg", "image/png")]
		[ProducesResponseType(StatusCodes.Status200OK)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
		[ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
		public async Task<IActionResult> GetContractContent(
			Guid apartmentId,
			Guid contractId,
			CancellationToken cancellationToken)
		{
			var result = await contractQueryService.GetContractContentAsync(
				apartmentId,
				contractId,
				cancellationToken);

			if (result.IsSuccess)
			{
				var content = result.Value!;

				return File(
					content.Content,
					content.ContentType,
					content.DownloadFileName,
					enableRangeProcessing: true);
			}

			return result.Failure switch
			{
				GetContractContentFailure.InvalidIdentity =>
					Unauthorized(),

				GetContractContentFailure.TenantNotOperational =>
					Conflict(),

				GetContractContentFailure.ApartmentNotFound or
				GetContractContentFailure.ContractNotFound =>
					NotFound(),

				GetContractContentFailure.FileMissing or
				GetContractContentFailure.InvalidFileMetadata or
				GetContractContentFailure.StorageFailed =>
					Problem(
						statusCode: StatusCodes.Status500InternalServerError,
						title: "get_contract_file_unavailable",
						detail: "File hợp đồng hiện không khả dụng."),

				_ => Problem(
					statusCode: StatusCodes.Status500InternalServerError,
					title: "get_contract_content_filed",
					detail: "Không thể đọc file hợp đồng.")
			};
		}
	}
}
