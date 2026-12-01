using EzCondo.BackEndServer.Contracts.Staffs;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.Staff
{
	public sealed class StaffQueryService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor)
		: IStaffQueryService
	{
		public async Task<StaffSearchResult> SearchAsync(
			SearchStaffRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			const int maxPageNumber = 100_000;
			const int maxPageSize = 100;

			if(request.PageNumber < 1 ||
				request.PageNumber > maxPageNumber ||
				request.PageSize < 1 ||
				request.PageSize > maxPageSize)
			{
				return StaffSearchResult.Failed(
					StaffSearchFailure.InvalidRequest);
			}

			var queryText = request.Query?.Trim() ?? string.Empty;

			if(queryText.Length == 0)
			{
				return StaffSearchResult.Failed(
					StaffSearchFailure.InvalidRequest);
			}

			if(!TryGetTenantIdentity(
				out var currentUserId,
				out var tenantId))
			{
				return StaffSearchResult.Failed(
					StaffSearchFailure.InvalidIdentity);
			}

			var currentUserIsActive =
				await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == currentUserId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active,
				cancellationToken);

			if (!currentUserIsActive)
			{
				return StaffSearchResult.Failed(
					StaffSearchFailure.InvalidIdentity);
			}

			var tenantIsOperation =
				await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == tenantId &&
					(
						x.Status == TenantStatusEnum.Trial ||
						x.Status == TenantStatusEnum.Active
					),
				cancellationToken);

			if (!tenantIsOperation)
			{
				return StaffSearchResult.Failed(
					StaffSearchFailure.TenantNotOperational);
			}

			var pattern = $"%{EscapeLikePattern(queryText)}%";

			var query =
				dbcontext.Users
					.AsNoTracking()
					.Where(user =>
						user.TenantId == tenantId &&
						!user.IsDeleted &&
						user.Status != UserStatusEnum.Inviting &&
						dbcontext.UserRoles.Any(userRole =>
							userRole.UserId == user.Id &&
							userRole.TenantId == tenantId &&
							userRole.Scope == RoleScopeEnum.Tenant &&
							userRole.RevokedAt == null &&
							userRole.Role.Scope == RoleScopeEnum.Tenant &&
							userRole.Role.TenantId == tenantId &&
							userRole.Role.Code == DbInitializer.StaffRoleCode &&
							!userRole.Role.IsDeleted) &&

						(
							EF.Functions.ILike(
								user.FullName,
								pattern,
								"\\")
							|| (
							user.Email != null &&
							EF.Functions.ILike(
								user.Email,
								pattern,
								"\\")
							)
							|| (
							user.PhoneNumber != null &&
							EF.Functions.ILike(
								user.PhoneNumber,
								pattern,
								"\\")
						)
					));

			var totalCount = await query.CountAsync(cancellationToken);

			var totalPages =
				totalCount == 0
					? 0
					: (int)Math.Ceiling(totalCount / (double)request.PageSize);

			if(totalCount == 0 ||
				request.PageNumber > totalPages)
			{
				return StaffSearchResult.Success(
					new StaffSearchResponse(
						request.PageNumber,
						request.PageSize,
						totalCount,
						totalPages,
						Array.Empty<StaffSearchItemResponse>()));
			}

			var skipLong =
				((long)request.PageNumber - 1L) * request.PageSize;

			if(skipLong > int.MaxValue)
			{
				return StaffSearchResult.Failed(
					StaffSearchFailure.InvalidRequest);
			}

			var rows = await query
				.OrderBy(x => x.FullName)
				.ThenBy(x => x.Id)
				.Skip((int)skipLong)
				.Take(request.PageSize)
				.Select(x => new StaffSearchItemResponse(
					x.Id,
					x.FullName,
					x.Email,
					x.PhoneNumber,
					x.Status,
					x.StaffStatus,
					x.FirstPasswordSetAt))
				.ToListAsync(cancellationToken);

			return StaffSearchResult.Success(
				new StaffSearchResponse(
					request.PageNumber,
					request.PageSize,
					totalCount,
					totalPages,
					rows));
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
					principal?
					.FindFirstValue(
						AppClaimTypes.Subject),
					out userId) &&

					Guid.TryParse(
					principal?
					.FindFirstValue(
						AppClaimTypes.TenantId),
					out tenantId);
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
