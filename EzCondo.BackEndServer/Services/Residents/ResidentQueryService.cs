using EzCondo.BackEndServer.Contracts.Residents;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.Residents
{
	public sealed class ResidentQueryService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor,
		ILogger<ResidentQueryService> logger,
		TimeProvider timeProvider)
		: IResidentQueryService
	{
		public async Task<GetResidentDetailResult> GetDetailAsync(
			Guid residentId, 
			CancellationToken cancellationToken = default)
		{
			if(!TryGetTenantIdentity(
				out var userId,
				out var tenantId))
			{
				return GetResidentDetailResult.Failed(
					ResidentQueryFailure.InvalidIdentity);
			}

			if(!await IsActiveUserAsync(
				userId,
				tenantId,
				cancellationToken))
			{
				return GetResidentDetailResult.Failed(
					ResidentQueryFailure.InvalidIdentity);
			}

			if(!await IsOperationalTenantAsync(
				tenantId,
				cancellationToken))
			{
				return GetResidentDetailResult.Failed(
					ResidentQueryFailure.TenantNotOperational);
			}

			var now = timeProvider.GetUtcNow();

			var rows = await
				(from resident in dbcontext.Users.AsNoTracking()

				 from apartment in dbcontext.Apartments.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.ApartmentRenter.HasValue &&
						x.ApartmentRenter.Value == resident.Id)

				 from contract in dbcontext.Contracts.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						x.ApartmentId == apartment.Id &&
						x.ResidentId.HasValue &&
						x.ResidentId.Value == resident.Id &&
						!x.IsDeleted &&
						x.StartsAt <= now &&
						x.EndsAt > now)
					.OrderByDescending(x => x.StartsAt)
					.ThenBy(x => x.Id)
					.Take(1)

				where resident.Id == residentId &&
				   resident.TenantId == tenantId &&
				   !resident.IsDeleted &&
				   resident.Status == UserStatusEnum.Active &&
				   dbcontext.UserRoles.Any(userRole =>
					   userRole.UserId == resident.Id &&
					   userRole.TenantId == tenantId &&
					   userRole.Scope == RoleScopeEnum.Tenant &&
					   userRole.RevokedAt == null &&
					   userRole.Role.Scope == RoleScopeEnum.Tenant &&
					   userRole.Role.TenantId == tenantId &&
					   userRole.Role.Code == DbInitializer.ResidentRoleCode &&
					   !userRole.Role.IsDeleted)

				 select new
				 {
					 ResidentId = resident.Id,
					 resident.FullName,
					 resident.AvatarUrl,
					 resident.Email,
					 resident.PhoneNumber,
					 resident.CitizenId,
					 resident.DateOfBirth,
					 resident.EmailConfirmed,
					 AccountStatus = resident.Status,
					 resident.CreatedAt,

					 ApartmentId = apartment.Id,
					 apartment.ApartmentNo,
					 apartment.AreaM2,
					 apartment.Bedroom,
					 apartment.BuildingBlock,
					 apartment.Floor,
					 apartment.InternalNote,
					 apartment.OccupancyStatus,

					 ContractId = contract.Id,
					 contract.ContractNo,
					 contract.StartsAt,
					 contract.EndsAt,
					 contract.OriginalFileName,
					 contract.ContentType,
					 contract.FileSizeBytes,
					 contract.ImportedBy,
					 ContractCreatedAt = contract.CreatedAt
				 })
				.OrderBy(x => x.ApartmentId)
				.ThenByDescending(x => x.StartsAt)
				.ThenBy(x => x.ContractId)
				.Take(2)
				.ToListAsync(cancellationToken);

			if (rows.Count > 1)
			{
				logger.LogWarning(
					"Phát hiện nhiều liên kết apartment/contract " +
						"đang hoạt động cho resident. TenantId={TenantId}, " +
						"ResidentId={ResidentId}, Count={Count}",
					tenantId,
					residentId,
					rows.Count);
			}

			var row = rows.FirstOrDefault();

			if (row is null)
			{
				return GetResidentDetailResult.Failed(
					ResidentQueryFailure.ResidentNotFound);
			}

			return GetResidentDetailResult.Success(
				new ResidentDetailResponse(
					row.ResidentId,
					row.FullName,
					row.Email,
					row.PhoneNumber,
					row.CitizenId,
					row.DateOfBirth,
					row.EmailConfirmed,
					row.AccountStatus,
					row.CreatedAt,

					new ResidentApartmentDetailResponse(
						row.ApartmentId,
						row.ApartmentNo,
						row.AreaM2,
						row.Bedroom,
						row.BuildingBlock,
						row.Floor,
						row.InternalNote,
						row.OccupancyStatus),

					new ResidentContractDetailResponse(
						row.ContractId,
						row.ContractNo,
						row.StartsAt,
						row.EndsAt,
						row.OriginalFileName,
						row.ContentType,
						row.FileSizeBytes,
						row.ImportedBy,
						row.ContractCreatedAt),
					row.AvatarUrl));
		}

		public async Task<SearchResidentsResult> SearchAsync(
			SearchResidentsRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			const int maxPageNumber = 100_000;
			const int maxPageSize = 100;

			if (request.PageNumber < 1 ||
				request.PageNumber > maxPageNumber ||
				request.PageSize < 1 ||
				request.PageSize > maxPageSize)
			{
				return SearchResidentsResult.Failed(
					ResidentQueryFailure.InvalidRequest);
			}

			if(!TryGetTenantIdentity(
				out var userId,
				out var tenantId))
			{
				return SearchResidentsResult.Failed(
					ResidentQueryFailure.InvalidIdentity);
			}

			if(!await IsActiveUserAsync(
				userId,
				tenantId,
				cancellationToken))
			{
				return SearchResidentsResult.Failed(
					ResidentQueryFailure.InvalidIdentity);
			}

			if(!await IsOperationalTenantAsync(
				tenantId,
				cancellationToken))
			{
				return SearchResidentsResult.Failed(
					ResidentQueryFailure.TenantNotOperational);
			}

			var queryText = request.Query?.Trim() ?? string.Empty;

			if (queryText.Length == 0)
			{
				return SearchResidentsResult.Failed(
					ResidentQueryFailure.InvalidRequest);
			}

			var now = timeProvider.GetUtcNow();

			var pattern = $"%{EscapeLikePattern(queryText)}%";

			var query =
				from resident in dbcontext.Users.AsNoTracking()

				from apartment in dbcontext.Apartments.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.ApartmentRenter.HasValue &&
						x.ApartmentRenter.Value == resident.Id)

				from contract in dbcontext.Contracts.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					x.ApartmentId == apartment.Id &&
					x.ResidentId.HasValue &&
					x.ResidentId.Value == resident.Id &&
					!x.IsDeleted &&
					x.StartsAt <= now &&
					x.EndsAt > now)
				.OrderByDescending(x => x.StartsAt)
				.ThenBy(x => x.Id)
				.Take(1)

				where resident.TenantId == tenantId &&
					!resident.IsDeleted &&
					resident.Status == UserStatusEnum.Active

					&& dbcontext.UserRoles.Any(userRole =>
						userRole.UserId == resident.Id &&
						userRole.TenantId == tenantId &&
						userRole.Scope == RoleScopeEnum.Tenant &&
						userRole.RevokedAt == null &&
						userRole.Role.Scope == RoleScopeEnum.Tenant &&
						userRole.Role.TenantId == tenantId &&
						userRole.Role.Code == DbInitializer.ResidentRoleCode &&
						!userRole.Role.IsDeleted) &&
					(
						(resident.Email != null &&
						EF.Functions.ILike(
							resident.Email,
							pattern,
							"\\")) ||


						(resident.PhoneNumber != null &&
						EF.Functions.ILike(
							resident.PhoneNumber,
							pattern,
							"\\")) ||

						(resident.CitizenId != null &&
						resident.CitizenId == queryText) ||

						EF.Functions.ILike(
							apartment.ApartmentNo,
							pattern,
							"\\")
					)
				select new
				{
					Resident = resident,
					Apartment = apartment,
					Contract = contract
				};

			var totalCount = await query.CountAsync(cancellationToken);

			var totalPages = totalCount == 0
				? 0
				: (int)Math.Ceiling(
					totalCount / (double)request.PageSize);

			if(totalCount == 0 ||
				request.PageNumber > totalPages)
			{
				return SearchResidentsResult.Success(
					new ResidentSearchResponse(
						request.PageNumber,
						request.PageSize,
						totalCount,
						totalPages,
						Array.Empty<ResidentSearchItemResponse>()));
			}

			var skipLong =
				((long)request.PageNumber - 1L) *
				request.PageSize;

			if (skipLong > int.MaxValue)
			{
				return SearchResidentsResult.Failed(
					ResidentQueryFailure.InvalidRequest);
			}

			var skip = (int)skipLong;

			var rows = await query
				.OrderBy(x => x.Resident.FullName)
				.ThenBy(x => x.Resident.Id)
				.Skip(skip)
				.Take(request.PageSize)
				.Select(x => new
				{
					ResidentId = x.Resident.Id,
					x.Resident.FullName,
					x.Resident.Email,
					x.Resident.PhoneNumber,
					x.Resident.CitizenId,
					ApartmentId = x.Apartment.Id,
					x.Apartment.ApartmentNo,
					x.Apartment.BuildingBlock,
					x.Apartment.Floor,
					ContractId = x.Contract.Id,
					x.Contract.ContractNo,
					x.Contract.EndsAt
				})
				.ToListAsync(cancellationToken);

			var items = rows
				.Select(x => new ResidentSearchItemResponse(
					x.ResidentId,
					x.FullName,
					x.Email,
					x.PhoneNumber,
					MaskCitizenId(x.CitizenId),
					x.ApartmentId,
					x.ApartmentNo,
					x.BuildingBlock,
					x.Floor,
					x.ContractId,
					x.ContractNo,
					x.EndsAt))
				.ToList();

			return SearchResidentsResult.Success(
				new ResidentSearchResponse(
					request.PageNumber,
					request.PageSize,
					totalCount,
					totalPages,
					items));
		}

		private async Task<bool> IsActiveUserAsync(
			Guid userId,
			Guid tenantId,
			CancellationToken cancellationToken)
		{
			return await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == userId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active,
				cancellationToken);
		}

		private async Task<bool> IsOperationalTenantAsync(
			Guid tenantId,
			CancellationToken cancellationToken)
		{
			return await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == tenantId &&
					(
						x.Status == TenantStatusEnum.Trial ||
						x.Status == TenantStatusEnum.Active
					),
				cancellationToken);
		}

		private bool TryGetTenantIdentity(
			out Guid userId,
			out Guid tenantId)
		{
			userId = Guid.Empty;
			tenantId = Guid.Empty;

			var principal = httpContextAccessor.HttpContext?.User;

			return
				Guid.TryParse(principal?.FindFirstValue(AppClaimTypes.Subject), out userId) &&
				Guid.TryParse(principal?.FindFirstValue(AppClaimTypes.TenantId), out tenantId);
		}

		private static string MaskCitizenId(string? citizenId)
		{
			if (string.IsNullOrWhiteSpace(citizenId))
			{
				return string.Empty;
			}

			if(citizenId.Length <= 4)
			{
				return new string('*', citizenId.Length);
			}

			return new string(
				'*',
				citizenId.Length - 4) + citizenId[^4..];
		}

		private static string EscapeLikePattern(string value)
		{
			return value
				.Replace("\\", "\\\\")
				.Replace("%", "\\%")
				.Replace("_", "\\_");
		}
	}
}
