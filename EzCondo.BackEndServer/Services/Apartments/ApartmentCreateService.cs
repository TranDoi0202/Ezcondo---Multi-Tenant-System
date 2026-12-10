using EzCondo.BackEndServer.Contracts.Apartments;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EzCondo.BackEndServer.Services.Apartments;

public sealed class ApartmentCreateService(
	ApplicationDbContext dbcontext,
	ICurrentIdentityContext currentIdentityContext,
	TimeProvider timeProvider,
	ILogger<ApartmentCreateService> logger)
	: IApartmentCreateService
{
	public async Task<CreateApartmentResult> CreateAsync(
		CreateApartmentRequest request,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(request);

		CurrentIdentity identity;

		try
		{
			identity = currentIdentityContext.GetRequired();
		}
		catch (UnauthorizedAccessException ex)
		{
			logger.LogWarning(
				ex,
				"Không xác định được danh tính khi tạo căn hộ.");

			return CreateApartmentResult.Failed(
				CreateApartmentFailure.InvalidIdentity);
		}

		if (identity.Scope != RoleScopeEnum.Tenant ||
			identity.TenantId is not Guid tenantId)
		{
			return CreateApartmentResult.Failed(
				CreateApartmentFailure.InvalidIdentity);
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
			return CreateApartmentResult.Failed(
				CreateApartmentFailure.InvalidIdentity);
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
			return CreateApartmentResult.Failed(
				CreateApartmentFailure.TenantNotOperational);
		}

		var apartmentNo = request.ApartmentNo?.Trim();
		var buildingBlock = NormalizeOptional(request.BuildingBlock);
		var internalNote = NormalizeOptional(request.InternalNote);

		if (string.IsNullOrWhiteSpace(apartmentNo) ||
			apartmentNo.Length > 50 ||
			request.AreaM2 <= 0m ||
			request.AreaM2 > 99999999.99m ||
			request.Bedroom < 0 ||
			request.Bedroom > 100 ||
			request.Floor is < 0 or > 200 ||
			(buildingBlock is not null && buildingBlock.Length > 50) ||
			(internalNote is not null && internalNote.Length > 1000))
		{
			return CreateApartmentResult.Failed(
				CreateApartmentFailure.InvalidRequest);
		}

		var duplicateApartment = await dbcontext.Apartments
			.AsNoTracking()
			.AnyAsync(x =>
				x.TenantId == tenantId &&
				x.ApartmentNo == apartmentNo,
			cancellationToken);

		if (duplicateApartment)
		{
			return CreateApartmentResult.Failed(
				CreateApartmentFailure.DuplicateApartmentNumber);
		}

		var now = timeProvider.GetUtcNow();
		var apartment = new Apartment
		{
			Id = Guid.NewGuid(),
			TenantId = tenantId,
			ApartmentNo = apartmentNo,
			AreaM2 = decimal.Round(
				request.AreaM2,
				2,
				MidpointRounding.AwayFromZero),
			Bedroom = request.Bedroom,
			BuildingBlock = buildingBlock,
			Floor = request.Floor,
			InternalNote = internalNote,
			OccupancyStatus = ApartmentOccupancyStatusEnum.Available,
			ApartmentRenter = null,
			IsDeleted = false,
			CreatedAt = now
		};

		dbcontext.Apartments.Add(apartment);

		try
		{
			await dbcontext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException ex)
			when (ex.GetBaseException() is PostgresException postgres &&
				postgres.SqlState == PostgresErrorCodes.UniqueViolation &&
				postgres.ConstraintName ==
					"IX_apartments_tenant_id_apartment_no")
		{
			logger.LogWarning(
				ex,
				"Số căn hộ {ApartmentNo} đã tồn tại trong tenant {TenantId}.",
				apartmentNo,
				tenantId);

			return CreateApartmentResult.Failed(
				CreateApartmentFailure.DuplicateApartmentNumber);
		}
		catch (DbUpdateException ex)
		{
			logger.LogError(
				ex,
				"Lỗi cơ sở dữ liệu khi tạo căn hộ {ApartmentNo} cho tenant {TenantId}.",
				apartmentNo,
				tenantId);

			return CreateApartmentResult.Failed(
				CreateApartmentFailure.PersistenceFailure);
		}

		return CreateApartmentResult.Success(
			new ApartmentCreateResponse(
				apartment.Id,
				apartment.TenantId,
				apartment.ApartmentNo,
				apartment.AreaM2,
				apartment.Bedroom,
				apartment.BuildingBlock,
				apartment.Floor,
				apartment.InternalNote,
				apartment.OccupancyStatus,
				HasContract: false,
				ResidentId: null,
				apartment.CreatedAt,
				apartment.UpdatedAt));
	}

	private static string? NormalizeOptional(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}

		return value.Trim();
	}
}
