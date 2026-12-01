using EzCondo.BackEndServer.Contracts.Staffs;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.Staff
{
	public sealed class StaffListService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor)
		: IStaffListService
	{
		public async Task<StaffListResult> GetListAsync(
			GetStaffListRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			const int maxPageNumber = 100_000;
			const int maxPageSize= 100;

			if(request.PageNumber < 1 ||
				request.PageNumber > maxPageNumber ||
				request.PageSize < 1 ||
				request.PageSize > maxPageSize)
			{
				return StaffListResult.Failed(
					StaffListFailure.InvalidRequest);
			}

			if(!TryGetTenantIdentity(
				out var currentUserId,
				out var tenantId))
			{
				return StaffListResult.Failed(
					StaffListFailure.InvalidIdentity);
			}

			var actorIsActive = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == currentUserId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active,
				cancellationToken);

			if (!actorIsActive)
			{
				return StaffListResult.Failed(
					StaffListFailure.InvalidIdentity);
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
				return StaffListResult.Failed(
					StaffListFailure.TenantNotOperational);
			}

			var query = dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active &&
					x.StaffStatus == StaffStatusEnum.Working &&

					dbcontext.UserRoles
						.Any(z =>
							z.UserId == x.Id &&
							z.TenantId == tenantId &&
							z.Scope == RoleScopeEnum.Tenant &&
							z.RevokedAt == null &&
							z.Role.Scope == RoleScopeEnum.Tenant &&
							z.Role.TenantId == tenantId &&
							z.Role.Code == DbInitializer.StaffRoleCode &&
							!z.Role.IsDeleted));

			var totalCount = await query.CountAsync(cancellationToken);

			var totalPages =
				totalCount == 0
				? 0
				: (int)Math.Ceiling(totalCount / (double)request.PageSize);

			if(totalCount == 0 ||
				request.PageNumber > totalPages)
			{
				return StaffListResult.Success(
					new StaffListResponse(
						request.PageNumber,
						request.PageSize,
						totalCount,
						totalPages,
						Array.Empty<StaffListItemResponse>()));
			}

			var skipLong = ((long)request.PageNumber - 1L) * request.PageSize;

			if(skipLong > int.MaxValue)
			{
				return StaffListResult.Failed(
					StaffListFailure.InvalidRequest);
			}

			var items = await query
				.OrderBy(x => x.FullName)
				.ThenBy(x => x.Id)
				.Skip((int)skipLong)
				.Take(request.PageSize)
				.Select(x =>
					new StaffListItemResponse(
						x.Id,
						x.FullName,
						x.Email,
						x.PhoneNumber,
						x.Status,
						x.StaffStatus,
						x.FirstPasswordSetAt,
						x.CreatedAt))
				.ToListAsync(cancellationToken);

			return StaffListResult.Success(
				new StaffListResponse(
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
				Guid.TryParse(
					principal?.FindFirstValue(AppClaimTypes.Subject),
					out userId) &&

					Guid.TryParse(
					principal?.FindFirstValue(AppClaimTypes.TenantId),
					out tenantId);
		}
	}
}
