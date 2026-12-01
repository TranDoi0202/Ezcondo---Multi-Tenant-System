using EzCondo.BackEndServer.Contracts.Notifications;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Infrastructure.Notifications
{
	public sealed class NotificationQueryService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor)
		: INotificationQueryService
	{
		public async Task<NotificationListResult> GetListAsync(
			GetNotificationListRequest request, 
			CancellationToken cancellationToken = default)
		{
			const int maxPageNumber = 100_000;
			const int maxPageSize= 100;

			if(request.PageNumber < 1 ||
				request.PageNumber > maxPageNumber ||
				request.PageSize < 1 ||
				request.PageSize > maxPageSize)
			{
				return NotificationListResult.Failed(
					NotificationListFailure.InvalidRequest);
			}

			if(!TryGetIdentity(
				out var userId,
				out var tenantId))
			{
				return NotificationListResult.Failed(
					NotificationListFailure.InvalidIdentity);
			}

			var userActive = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == userId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active,
				cancellationToken);

			if (!userActive)
			{
				return NotificationListResult.Failed(
					NotificationListFailure.InvalidIdentity);
			}

			var tenantOperational = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == tenantId &&
					(
						x.Status == TenantStatusEnum.Trial ||
						x.Status == TenantStatusEnum.Active
					),
				cancellationToken);

			if (!tenantOperational)
			{
				return NotificationListResult.Failed(
					NotificationListFailure.TenantNotOperational);
			}

			var baseQuery = dbcontext.Notifications
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					x.RecipientUserId == userId);

			var unreadCount = await baseQuery
				.CountAsync(x => x.ReadAt == null, 
				cancellationToken);

			var query = request.UnreadOnly
				? baseQuery.Where(x => x.ReadAt == null)
				: baseQuery;

			var totalCount = await query.CountAsync(cancellationToken);

			var totalPages = totalCount == 0
				? 0
				: (int)Math.Ceiling(totalCount / (double)request.PageSize);

			if (totalCount == 0 ||
				request.PageNumber > totalPages)
			{
				return NotificationListResult.Success(
					new NotificationListResponse(
						request.PageNumber,
						request.PageSize,
						totalCount,
						totalPages,
						unreadCount,
						Array.Empty<NotificationListItemResponse>()));
			}

			var skip = ((long)request.PageNumber - 1L) * request.PageSize;

			if(skip > int.MaxValue)
			{
				return NotificationListResult.Failed(
					NotificationListFailure.InvalidRequest);
			}

			var rows = await query
				.OrderByDescending(x => x.CreatedAt)
				.ThenByDescending(x => x.Id)
				.Skip((int)skip)
				.Take(request.PageSize)
				.Select(x =>
					new NotificationListItemResponse(
						x.Id,
						x.Type,
						x.Title,
						x.Body,
						x.ReferenceType,
						x.ReferenceId,
						x.CreatedAt,
						x.ReadAt))
				.ToListAsync(cancellationToken);

			return NotificationListResult.Success(
				new NotificationListResponse(
					request.PageNumber,
					request.PageSize,
					totalCount,
					totalPages,
					unreadCount,
					rows));
		}

		private bool TryGetIdentity(
		out Guid userId,
		out Guid tenantId)
		{
			userId = Guid.Empty;
			tenantId = Guid.Empty;

			var principal =
				httpContextAccessor.HttpContext?.User;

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
