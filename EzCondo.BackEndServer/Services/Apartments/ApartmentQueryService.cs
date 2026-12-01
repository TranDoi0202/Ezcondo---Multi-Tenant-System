using EzCondo.BackEndServer.Contracts.Apartments;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.Apartments
{
	public sealed class ApartmentQueryService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor)
		: IApartmentQueryService
	{
		public async Task<SearchApartmentsResult> SearchAsync(
			SearchApartmentsRequest request, 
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
				return SearchApartmentsResult.Failed(
					SearchApartmentsFailure.InvalidIdentity);
			}

			var activeUser = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == userId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active,
				cancellationToken);

			if (!activeUser)
			{
				return SearchApartmentsResult.Failed(
					SearchApartmentsFailure.InvalidIdentity);
			}

			var operationalTenant = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == tenantId &&
					(
						x.Status == TenantStatusEnum.Active ||
						x.Status == TenantStatusEnum.Trial
					),
				cancellationToken);

			if (!operationalTenant)
			{
				return SearchApartmentsResult.Failed(
					SearchApartmentsFailure.TenantNotOperational);
			}

			var query = from apartment in dbcontext.Apartments.AsNoTracking()
						join resident in dbcontext.Users
							.AsNoTracking()
							.Where(x =>
								x.TenantId == tenantId &&
								!x.IsDeleted)
							on apartment.ApartmentRenter equals resident.Id
							into residentGroup
						from resident in residentGroup.DefaultIfEmpty()
						where apartment.TenantId == tenantId &&
							!apartment.IsDeleted
						select new
						{
							Apartment = apartment,
							Resident = resident
						};

			var normalizeQuery = request.Query?.Trim();

			if (normalizeQuery?.Length > 100)
			{
				throw new ArgumentOutOfRangeException(
					nameof(request.Query));
			}

			if (!string.IsNullOrWhiteSpace(normalizeQuery))
			{
				var pattern = $"%{EscapeLikePattern(normalizeQuery)}%";

				query = query.Where(x =>
					EF.Functions.ILike(
						x.Apartment.ApartmentNo,
						pattern,
						"\\") ||
						
					(x.Resident != null &&
					(
						EF.Functions.ILike(
							x.Resident.FullName,
							pattern,
							"\\") ||
							
						x.Resident.Email != null &&
						EF.Functions.ILike(
							x.Resident.Email,
							pattern,
							"\\")) ||

						(x.Resident!.PhoneNumber != null &&
						EF.Functions.ILike(
							x.Resident.PhoneNumber,
							pattern,
							"\\"))
					));
			}

			var totalCount = await query.CountAsync(cancellationToken);

			var totalPages = totalCount == 0
				? 0
				: (int)Math.Ceiling(
					totalCount / (double)request.PageSize);

			if(totalCount == 0 ||
				request.PageNumber > totalPages)
			{
				return SearchApartmentsResult.Success(
					new ApartmentSearchResponse(
						request.PageNumber,
						request.PageSize,
						totalCount,
						totalPages,
						Array.Empty<ApartmentSearchItemResponse>()));
			}

			var skip = checked(
				(request.PageNumber - 1) * request.PageSize);

			var rows = await query
				.OrderBy(x => x.Apartment.ApartmentNo)
				.ThenBy(x => x.Apartment.Id)
				.Skip(skip)
				.Take(request.PageSize)
				.Select(x => new
				{
					ApartmentId = x.Apartment.Id,
					x.Apartment.ApartmentNo,
					x.Apartment.AreaM2,
					x.Apartment.Bedroom,
					OccupancyStatus = x.Apartment.OccupancyStatus,
					x.Apartment.CreatedAt,
					x.Apartment.UpdatedAt,

					ResidentId = x.Resident == null
						? (Guid?)null
						: x.Resident.Id,

					ResidentFullName = x.Resident == null
						? null
						: x.Resident.FullName,

					ResidentEmail = x.Resident == null
						? null
						: x.Resident.Email,

					ResidentPhoneNumber = x.Resident == null
						? null
						: x.Resident.PhoneNumber
				})
				.ToListAsync(cancellationToken);

			var items = rows
				.Select(x =>
					new ApartmentSearchItemResponse(
						x.ApartmentId,
						x.ApartmentNo,
						x.AreaM2,
						x.Bedroom,
						x.OccupancyStatus == ApartmentOccupancyStatusEnum.Occupied,
						x.ResidentId.HasValue
							? new ApartmentResidentSummaryResponse(
								x.ResidentId.Value,
								x.ResidentFullName!,
								x.ResidentEmail,
								x.ResidentPhoneNumber)
							: null,
						x.OccupancyStatus,
						x.CreatedAt,
						x.UpdatedAt))
				.ToList();

			return SearchApartmentsResult.Success(
				new ApartmentSearchResponse(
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

		private static string EscapeLikePattern(string value)
		{
			return value
				.Replace("\\", "\\\\")
				.Replace("%", "\\%")
				.Replace("_", "\\_");
		}
	}
}
