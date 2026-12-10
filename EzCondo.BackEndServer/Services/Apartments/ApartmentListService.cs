using EzCondo.BackEndServer.Contracts.Apartments;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace EzCondo.BackEndServer.Services.Apartments;

public sealed class ApartmentListService(
	ApplicationDbContext dbcontext,
	ICurrentIdentityContext currentIdentityContext,
	ILogger<ApartmentListService> logger)
	: IApartmentListService
{
	public async Task<GetApartmentListResult> GetListAsync(
		CancellationToken cancellationToken = default)
	{
		CurrentIdentity identity;

		try
		{
			identity = currentIdentityContext.GetRequired();
		}
		catch (UnauthorizedAccessException ex)
		{
			logger.LogWarning(
				ex,
				"Không xác định được danh tính khi lấy danh sách căn hộ.");

			return GetApartmentListResult.Failed(
				GetApartmentListFailure.InvalidIdentity);
		}

		if (identity.Scope != RoleScopeEnum.Tenant ||
			identity.TenantId is not Guid tenantId)
		{
			return GetApartmentListResult.Failed(
				GetApartmentListFailure.InvalidIdentity);
		}

		var activeUser = await dbcontext.Users
			.AsNoTracking()
			.AnyAsync(x =>
				x.Id == identity.UserId &&
				x.TenantId == tenantId &&
				!x.IsDeleted &&
				x.Status == UserStatusEnum.Active,
			cancellationToken);

		if (!activeUser)
		{
			return GetApartmentListResult.Failed(
				GetApartmentListFailure.InvalidIdentity);
		}

		var tenantOperational = await dbcontext.Tenants
			.AsNoTracking()
			.AnyAsync(x =>
				x.Id == tenantId &&
				(
					x.Status == TenantStatusEnum.Active ||
					x.Status == TenantStatusEnum.Trial
				),
			cancellationToken);

		if (!tenantOperational)
		{
			return GetApartmentListResult.Failed(
				GetApartmentListFailure.TenantNotOperational);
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

		try
		{
			var rows = await query
				.OrderBy(x => x.Apartment.ApartmentNo)
				.ThenBy(x => x.Apartment.Id)
				.Select(x => new
				{
					ApartmentId = x.Apartment.Id,
					TenantId = x.Apartment.TenantId,
					x.Apartment.ApartmentNo,
					x.Apartment.AreaM2,
					x.Apartment.Bedroom,
					x.Apartment.BuildingBlock,
					x.Apartment.Floor,
					x.Apartment.InternalNote,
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
						: x.Resident.PhoneNumber,
					OccupancyStatus = x.Apartment.OccupancyStatus,
					x.Apartment.CreatedAt,
					x.Apartment.UpdatedAt
				})
				.ToListAsync(cancellationToken);

			var items = rows
				.Select(x => new ApartmentListItemResponse(
					x.ApartmentId,
					x.TenantId,
					x.ApartmentNo,
					x.AreaM2,
					x.Bedroom,
					x.BuildingBlock,
					x.Floor,
					x.InternalNote,
					x.ResidentId,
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

			return GetApartmentListResult.Success(
				new ApartmentListResponse(items));
		}
		catch (DbException ex)
		{
			logger.LogError(
				ex,
				"Lỗi cơ sở dữ liệu khi lấy danh sách căn hộ của tenant {TenantId}.",
				tenantId);

			return GetApartmentListResult.Failed(
				GetApartmentListFailure.PersistenceFailure);
		}
	}
}
