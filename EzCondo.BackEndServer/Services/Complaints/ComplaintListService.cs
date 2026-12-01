using EzCondo.BackEndServer.Contracts.Complaints;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.Complaints
{
	public sealed class ComplaintListService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor)
		: IComplaintListService
	{
		public async Task<GetComplaintListResult> GetListAsync(
			GetComplaintListRequest request, 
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
				return GetComplaintListResult.Failed(
					ComplaintListFailure.InvalidRequest);
			}

			if(!TryGetTenantIdentity(
				out var userId,
				out var tenantId))
			{
				return GetComplaintListResult.Failed(
					ComplaintListFailure.InvalidIdentity);
			}

			if(request.Status.HasValue &&
				!Enum.IsDefined(typeof(ComplaintStatusEnum), request.Status.Value))
			{
				return GetComplaintListResult.Failed(
					ComplaintListFailure.InvalidRequest);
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
				return GetComplaintListResult.Failed(
					ComplaintListFailure.InvalidIdentity);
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
				return GetComplaintListResult.Failed(
					ComplaintListFailure.TenantNotOperational);
			}

			var query =
				from complaint in dbcontext.Complaints.AsNoTracking()

				join resident in dbcontext.Users.AsNoTracking()
					on complaint.CreatedByResident equals resident.Id

				join staff in dbcontext.Users.AsNoTracking()
					on complaint.ReceivedByStaff equals staff.Id
					into staffGroup

				from staff in staffGroup.DefaultIfEmpty()

				where complaint.TenantId == tenantId &&
					!complaint.IsDeleted &&
					resident.TenantId == tenantId &&
					(
						staff == null ||
						staff.TenantId == tenantId
					)

				select new
				{
					ComplaintId = complaint.Id,
					complaint.Title,
					complaint.Message,
					complaint.Status,
					complaint.CreatedAt,
					complaint.UpdatedAt,
					complaint.ResolvedAt,

					ResidentId = resident.Id,
					ResidentFullName = resident.FullName,
					ResidentEmail = resident.Email,
					ResidentPhoneNumber = resident.PhoneNumber,

					ReceivedByStaffId =
						staff == null
							? (Guid?)null
							: staff.Id,

					ReceivedByStaffName =
						staff == null
							? null
							: staff.FullName
				};

			if (request.Status.HasValue)
			{
				query = query.Where(x =>
					x.Status == request.Status.Value);
			}

			var totalCount = await query.CountAsync(cancellationToken);

			var totalPages = totalCount == 0
				? 0
				: (int)Math.Ceiling(totalCount / (double)request.PageSize);

			if(totalCount == 0 ||
				request.PageNumber > totalPages)
			{
				return GetComplaintListResult.Success(
					new ComplaintListResponse(
						request.PageNumber,
						request.PageSize,
						totalCount,
						totalPages,
						Array.Empty<ComplaintListItemResponse>()));
			}

			var skipLong = ((long)request.PageNumber - 1L) * request.PageSize;

			if(skipLong > int.MaxValue)
			{
				return GetComplaintListResult.Failed(
					ComplaintListFailure.InvalidRequest);
			}

			var rows = await query
				.OrderByDescending(x => x.CreatedAt)
				.ThenByDescending(x => x.ComplaintId)
				.Skip((int)skipLong)
				.Take(request.PageSize)
				.ToListAsync(cancellationToken);

			var items = rows
				.Select(x =>
					new ComplaintListItemResponse(
						x.ComplaintId,
						x.Title,
						x.Message,
						x.Status,
						x.CreatedAt,
						x.UpdatedAt,
						x.ResolvedAt,

						x.ResidentId,
						x.ResidentFullName,
						x.ResidentEmail,
						x.ResidentPhoneNumber,
						x.ReceivedByStaffId,
						x.ReceivedByStaffName))
				.ToList();

			return GetComplaintListResult.Success(
				new ComplaintListResponse(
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
	}
}
