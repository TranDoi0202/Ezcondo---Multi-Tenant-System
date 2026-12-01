using EzCondo.BackEndServer.Contracts.Residents;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.Residents
{
	public sealed class ResidentListService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor,
		TimeProvider timeProvider)
		: IResidentListService
	{
		public async Task<GetResidentListResult> GetListAsync(
			GetResidentListRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if(request.PageNumber < 1)
			{
				throw new ArgumentOutOfRangeException(
					nameof(request.PageNumber));
			}

			if(request.PageSize is < 1 or > 100)
			{
				throw new ArgumentOutOfRangeException(
					nameof(request.PageSize));
			}

			if(!TryGetTenantIdentity(
				out var userId,
				out var tenantId))
			{
				return GetResidentListResult.Failed(
					GetResidentListFailure.InvalidIdentity);
			}

			var currentUserIsActive = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == userId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active,
				cancellationToken);

			if (!currentUserIsActive)
			{
				return GetResidentListResult.Failed(
					GetResidentListFailure.InvalidIdentity);
			}

			var tenantIsOperational = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == tenantId &&
					(
						x.Status == TenantStatusEnum.Trial ||
						x.Status == TenantStatusEnum.Active
					),
				cancellationToken);

			if (!tenantIsOperational)
			{
				return GetResidentListResult.Failed(
					GetResidentListFailure.TenantNotOperational);
			}

			var apartmentNo = request.AprtmentNo?.Trim();

			var buildingBlock = request.BuildingBlock?.Trim();

			var now = timeProvider.GetUtcNow();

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
					resident.Status == UserStatusEnum.Active &&

					dbcontext.UserRoles.Any(
						userRole =>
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
					Resident = resident,
					Apartment = apartment,
					Contract = contract
				};

			if (!string.IsNullOrWhiteSpace(apartmentNo))
			{
				query = query.Where(
					x => x.Apartment.ApartmentNo == apartmentNo);
			}

			if (!string.IsNullOrWhiteSpace(buildingBlock))
			{
				query = query.Where(
					x => x.Apartment.BuildingBlock == buildingBlock);
			}

			var totalCount = await query.CountAsync(cancellationToken);

			var totalPages = totalCount == 0
				? 0
				: (int)Math.Ceiling(totalCount / (double)request.PageSize);

			if(totalCount == 0 ||
				request.PageNumber > totalPages)
			{
				return GetResidentListResult.Success(
					new ResidentListResponse(
						request.PageNumber,
						request.PageSize,
						totalCount,
						totalPages,
						Array.Empty<ResidentListItemResponse>()));
			}

			var skip = checked((request.PageNumber - 1) * request.PageSize);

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
					AccountStatus = x.Resident.Status,

					ApartmentId = x.Apartment.Id,
					x.Apartment.ApartmentNo,
					x.Apartment.BuildingBlock,
					x.Apartment.Floor,

					ContractId = x.Contract.Id,
					x.Contract.ContractNo,
					x.Contract.StartsAt,
					x.Contract.EndsAt
				})
				.ToListAsync(cancellationToken);

			var items = rows
				.Select(x =>
					new ResidentListItemResponse(
						x.ResidentId,
						x.FullName,
						x.Email,
						x.PhoneNumber,
						MaskCitizenId(x.CitizenId),
						x.AccountStatus,
						x.ApartmentId,
						x.ApartmentNo,
						x.BuildingBlock,
						x.Floor,
						x.ContractId,
						x.ContractNo,
						x.StartsAt,
						x.EndsAt))
				.ToList();

			return GetResidentListResult.Success(
				new ResidentListResponse(
					request.PageNumber,
					request.PageSize,
					totalCount,
					totalPages,
					items));
		}

		private bool TryGetTenantIdentity(
			out Guid userId,
			out Guid tenantId)
		{
			userId = Guid.Empty;
			tenantId = Guid.Empty;

			var principal = httpContextAccessor.HttpContext?.User;

			return
				Guid.TryParse(principal?.FindFirstValue(AppClaimTypes.Subject),
					out userId) &&
				Guid.TryParse(principal?.FindFirstValue(AppClaimTypes.TenantId),
					out tenantId);
		}

		private static string? MaskCitizenId(string? citizenId)
		{
			if (string.IsNullOrWhiteSpace(citizenId))
			{
				return null;
			}

			if(citizenId.Length <= 4)
			{
				return new string('*', citizenId.Length);
			}

			return new string(
				'*',
				citizenId.Length - 4) + citizenId[^4..];
		}
	}
}
