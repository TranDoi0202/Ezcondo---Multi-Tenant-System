using EzCondo.BackEndServer.Contracts.Contracts;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Infrastructure.Contracts;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;
using System.Net.Mime;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.Contracts
{
	public sealed class ContractImportService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor,
		IContractFileValidator fileValidator,
		IContractFileStorage fileStorage,
		ILogger<ContractImportService> logger)
		: IContractImportService
	{
		public async Task<ImportApartmentContractResult> ImportAsync(
			Guid apartmentId, 
			ImportApartmentContractRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if(!TryGetIdentity(
				out var userId,
				out var tenantId))
			{
				return ImportApartmentContractResult.Failed(
					ImportApartmentContractFailure.InvalidIdentity);
			}

			var contractNo = request.ContractNo.Trim();

			if(contractNo.Length is < 1 or > 80 ||
				request.StartsAt is null ||
				request.EndsAt is null ||
				request.EndsAt <= request.StartsAt)
			{
				return ImportApartmentContractResult.Failed(
					ImportApartmentContractFailure.ContractPeriodInvalid);
			}

			var activeUser = await dbcontext.Users//
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == userId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active,
				cancellationToken);

			if (!activeUser)
			{
				return ImportApartmentContractResult.Failed(
					ImportApartmentContractFailure.InvalidIdentity);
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
				return ImportApartmentContractResult.Failed(
					ImportApartmentContractFailure.TenantNotOperational);
			}

			if (request.ResidentId.HasValue)
			{
				var residentExists = await dbcontext.UserRoles
					.AsNoTracking()
					.AnyAsync(x =>
						x.UserId == request.ResidentId.Value
						&& x.TenantId == tenantId
						&& x.Scope == RoleScopeEnum.Tenant
						&& x.RevokedAt == null
						&& x.Role.TenantId == tenantId
						&& x.Role.Scope == RoleScopeEnum.Tenant
						&& x.Role.Code == DbInitializer.ResidentRoleCode
						&& !x.Role.IsDeleted
						&& x.User.TenantId == tenantId
						&& !x.User.IsDeleted
						&& x.User.Status == UserStatusEnum.Active,
						cancellationToken);

				if (!residentExists)
				{
					return ImportApartmentContractResult.Failed(
						ImportApartmentContractFailure.ResidentNotFound);
				}
			}

			var fileValidation = await fileValidator.ValidateAsync(
				request.File,
				cancellationToken);

			if (!fileValidation.IsValid)
			{
				return ImportApartmentContractResult.Failed(
					fileValidation.Failure switch
					{
						ContractFileValidationFailure.Required =>
							ImportApartmentContractFailure.FileRequired,

						ContractFileValidationFailure.TooLarge =>
							ImportApartmentContractFailure.FileTooLarge,

						ContractFileValidationFailure.UnsupportedType =>
							ImportApartmentContractFailure.UnsupportedFileType,

						ContractFileValidationFailure.InvalidSignature =>
							ImportApartmentContractFailure.InvalidFileSignature,

						_ => ImportApartmentContractFailure.InvalidRequest
					});
			}

			var startsAt = request.StartsAt.Value.ToUniversalTime();

			var endsAt = request.EndsAt.Value.ToUniversalTime();

			var contractId = Guid.NewGuid();

			StoredContractFile? storedFile = null;

			try
			{
				storedFile = await fileStorage.SaveAsync(
					tenantId,
					contractId,
					request.File!,
					fileValidation.Extension!,
					fileValidation.ContentType!,
					cancellationToken);

				await using var transaction = await dbcontext.Database
					.BeginTransactionAsync(
						IsolationLevel.Serializable,
						cancellationToken);

				var apartment = await dbcontext.Apartments
				.SingleOrDefaultAsync(
					x =>
						x.Id == apartmentId
						&& x.TenantId == tenantId
						&& !x.IsDeleted,
					cancellationToken);

				if (apartment is null)
				{
					return ImportApartmentContractResult.Failed(
						ImportApartmentContractFailure.ApartmentNotFound);
				}

				var duplicateNo = await dbcontext.Contracts
					.AnyAsync(
						x =>
							x.TenantId == tenantId &&
							x.ContractNo == contractNo &&
							!x.IsDeleted,
						cancellationToken);

				if (duplicateNo)//
				{
					await DeleteStoredFileSafeAsync(
						storedFile,
						CancellationToken.None);

					return ImportApartmentContractResult.Failed(
						ImportApartmentContractFailure.ContractNoAlreadyExists);
				}//

				var overlappingContract = await dbcontext.Contracts
					.AnyAsync(x =>
						x.TenantId == tenantId &&
						x.ApartmentId == apartmentId &&
						!x.IsDeleted &&
						x.StartsAt < endsAt &&
						x.EndsAt > startsAt,
					cancellationToken);

				if (overlappingContract)//
				{
					await DeleteStoredFileSafeAsync(
						storedFile,
						CancellationToken.None);

					return ImportApartmentContractResult.Failed(
						ImportApartmentContractFailure.ContractPeriodOverlaps);
				}//

				var contract = new Contract
				{
					Id = contractId,
					TenantId = tenantId,
					ApartmentId = apartmentId,
					ResidentId = request.ResidentId,
					ContractNo = contractNo,
					StartsAt = startsAt,
					EndsAt = endsAt,
					StorageKey = storedFile.StorageKey,
					OriginalFileName = storedFile.OriginalFileName,
					ContentType = storedFile.ContentType,
					FileSizeBytes = storedFile.FileSizeBytes,
					Sha256Hash = storedFile.Sha256Hash,
					ImportedBy = userId
				};

				apartment.OccupancyStatus =
					ApartmentOccupancyStatusEnum.Occupied;

				if (request.ResidentId.HasValue)
				{
					apartment.ApartmentRenter = request.ResidentId.Value;
				}

				dbcontext.Contracts.Add(contract);

				await dbcontext.SaveChangesAsync(cancellationToken);

				await transaction.CommitAsync(cancellationToken);

				return ImportApartmentContractResult.Success(
					new ImportedApartmentContractResponse(
						contract.Id,
						contract.TenantId,
						contract.ApartmentId,
						contract.ResidentId,
						contract.ContractNo,
						contract.StartsAt,
						contract.EndsAt,
						contract.OriginalFileName,
						contract.ContentType,
						contract.FileSizeBytes,
						contract.ImportedBy,
						contract.CreatedAt,
						apartment.OccupancyStatus,
						"Import hợp đồng thành công. " +
							"Căn hộ đã chuyển sang trạng thái đã được thuê/mua."));
			}
			catch (DbUpdateConcurrencyException)
			{
				await DeleteStoredFileSafeAsync(
					storedFile,
					CancellationToken.None);

				return ImportApartmentContractResult.Failed(
					ImportApartmentContractFailure.ConcurrencyConflict);
			}
			catch(DbUpdateException exception)
			{
				await DeleteStoredFileSafeAsync(
					storedFile,
					CancellationToken.None);

				if(exception.GetBaseException()
					is PostgresException postgresException &&
					postgresException.SqlState == "23505")
				{
					return ImportApartmentContractResult.Failed(
						ImportApartmentContractFailure.ContractNoAlreadyExists);
				}

				throw;
			}
			catch(IOException exception)
			{
				logger.LogError(
					exception,
					"Không thể lưu file hợp đồng cho apartment {Apartment}.",
					apartmentId);

				return ImportApartmentContractResult.Failed(
					ImportApartmentContractFailure.StorageFailed);
			}
		}

		private async Task DeleteStoredFileSafeAsync(
			StoredContractFile? storedFile, 
			CancellationToken cancellationToken)
		{
			if(storedFile is null)
			{
				return;
			}

			try
			{
				await fileStorage.DeleteAsync(
					storedFile.StorageKey,
					cancellationToken);
			}
			catch(Exception exception)
			{
				logger.LogError(
					exception,
					"Không thể xóa file tạm {StorageKey}.",
					storedFile.StorageKey);
			}
		}

		private bool TryGetIdentity(
			out Guid userId,
			out Guid tenantId)
		{
			userId = Guid.Empty;
			tenantId = Guid.Empty;

			var principal = httpContextAccessor.HttpContext?.User;

			return
				Guid.TryParse(principal?.FindFirstValue(AppClaimTypes.Subject),
				out userId)
				&&
				Guid.TryParse(principal?.FindFirstValue(AppClaimTypes.TenantId),
				out tenantId);
		}
	}
}
