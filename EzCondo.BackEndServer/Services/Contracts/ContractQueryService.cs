using EzCondo.BackEndServer.Contracts.Contracts;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Infrastructure.Contracts;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.Contracts
{
	public sealed class ContractQueryService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor,
		IContractFileStorage fileStorage,
		TimeProvider timeProvider,
		ILogger<ContractQueryService> logger)
		: IContractQueryService
	{
		public async Task<GetApartmentContractsResult> GetApartmentContractsAsync(
			Guid apartmentId, 
			GetApartmentContractsRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if(request.PageNumber < 1 ||
				request.PageSize is < 1 or > 100)
			{
				throw new ArgumentOutOfRangeException(nameof(request));
			}

			if(!TryGetIdentity(
				out var userId,
				out var tenantId))
			{
				return GetApartmentContractsResult.Failed(
					GetApartmentContractsFailure.InvalidIdentity);
			}

			if(!await IsActiveUserAsync(
				userId,
				tenantId,
				cancellationToken))
			{
				return GetApartmentContractsResult.Failed(
					GetApartmentContractsFailure.InvalidIdentity);
			}

			if(!await IsOperationalTenantAsync(
				tenantId,
				cancellationToken))
			{
				return GetApartmentContractsResult.Failed(
					GetApartmentContractsFailure.TenantNotOperational);
			}

			var apartmentExists = await dbcontext.Apartments
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == apartmentId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
				cancellationToken);

			if (!apartmentExists)
			{
				return GetApartmentContractsResult.Failed(
					GetApartmentContractsFailure.ApartmentNotFound);
			}

			var contractsQuery =
				from contract in dbcontext.Contracts.AsNoTracking()
				join resident in dbcontext.Users.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted)
				on contract.ResidentId equals (Guid?)resident.Id
				into residentGroup
				from resident in residentGroup.DefaultIfEmpty()
				where contract.TenantId == tenantId &&
					contract.ApartmentId == apartmentId &&
					!contract.IsDeleted
				select new
				{
					Contract = contract,
					ResidentName = resident == null
						? null
						: resident.FullName
				};

			var totalCount = await contractsQuery.CountAsync(cancellationToken);

			var totalPages = totalCount == 0
				? 0
				: (int)Math.Ceiling(totalCount / (double)request.PageSize);

			if(totalCount == 0 ||
				request.PageNumber > totalPages)
			{
				return GetApartmentContractsResult.Success(
					new ApartmentContractsResponse(
						apartmentId,
						request.PageNumber,
						request.PageSize,
						totalCount,
						totalPages,
						Array.Empty<ContractListItemResponse>()));
			}

			var skip = checked(
				(request.PageNumber - 1) * request.PageSize);

			var rows = await contractsQuery
				.OrderByDescending(x => x.Contract.StartsAt)
				.ThenByDescending(x => x.Contract.CreatedAt)
				.Skip(skip)
				.Take(request.PageSize)
				.ToListAsync(cancellationToken);

			var now = timeProvider.GetUtcNow();

			var items = rows
				.Select(x =>
				{
					var contract = x.Contract;

					return new ContractListItemResponse(
						contract.Id,
						contract.ApartmentId,
						contract.ResidentId,
						x.ResidentName,
						contract.ContractNo,
						contract.StartsAt,
						contract.EndsAt,
						GetLifecycleStatus(
							contract.StartsAt,
							contract.EndsAt,
							now),
						contract.OriginalFileName,
						contract.ContentType,
						contract.FileSizeBytes,
						contract.ImportedBy,
						contract.CreatedAt);
				})
				.ToList();

			return GetApartmentContractsResult.Success(
				new ApartmentContractsResponse(
					apartmentId,
					request.PageNumber,
					request.PageSize,
					totalCount,
					totalPages,
					items));
		}//

		public async Task<GetContractContentResult> GetContractContentAsync(
			Guid apartmentId, 
			Guid contractId, 
			CancellationToken cancellationToken = default)
		{
			if(!TryGetIdentity(
				out var userId,
				out var tenantId))
			{
				return GetContractContentResult.Failed(
					GetContractContentFailure.InvalidIdentity);
			}

			if(!await IsActiveUserAsync(
				userId,
				tenantId,
				cancellationToken))
			{
				return GetContractContentResult.Failed(
					GetContractContentFailure.InvalidIdentity);
			}

			if(!await IsOperationalTenantAsync(
				tenantId,
				cancellationToken))
			{
				return GetContractContentResult.Failed(
					GetContractContentFailure.TenantNotOperational);
			}

			var apartmentExists = await dbcontext.Apartments
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == apartmentId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
				cancellationToken);

			if (!apartmentExists)
			{
				return GetContractContentResult.Failed(
					GetContractContentFailure.ApartmentNotFound);
			}

			var contract = await dbcontext.Contracts
				.AsNoTracking()
				.SingleOrDefaultAsync(x =>
					x.Id == contractId &&
					x.TenantId == tenantId &&
					x.ApartmentId == apartmentId &&
					!x.IsDeleted,
				cancellationToken);

			if(contract is null)
			{
				return GetContractContentResult.Failed(
					GetContractContentFailure.ContractNotFound);
			}

			if (!IsAllowedContentType(contract.ContentType))
			{
				logger.LogError(
					"Hợp đồng {ContractId} có kiểu nội dung không hợp lệ {ContentType}.",
					contract.Id,
					contract.ContentType);

				return GetContractContentResult.Failed(
					GetContractContentFailure.InvalidFileMetadata);
			}

			StoredContractContent? storedContent;

			try
			{
				storedContent = await fileStorage.OpenReadAsync(
					contract.StorageKey,
					cancellationToken);
			}
			catch(IOException exception)
			{
				logger.LogError(
					exception,
					"Không thể đọc nội dung hợp đồng {ContractId}.",
					contract.Id);

				return GetContractContentResult.Failed(
					GetContractContentFailure.StorageFailed);
			}
			catch(InvalidOperationException exception)
			{
				logger.LogError(
					exception,
					"Khóa lưu trữ không hợp lệ cho hợp đồng {ContractId}.",
					contract.Id);

				return GetContractContentResult.Failed(
					GetContractContentFailure.StorageFailed);
			}

			if(storedContent is null)
			{
				logger.LogError(
					"Siêu dữ liệu hợp đồng tồn tại nhưng tệp tin bị thiếu. " +
					"ContractId: {Contractid}.",
					contract.Id);

				return GetContractContentResult.Failed(
					GetContractContentFailure.FileMissing);
			}

			return GetContractContentResult.Success(
				new ContractContentStream(
					storedContent.Content,
					contract.ContentType,
					CreateSafeFileName(
						contract.OriginalFileName,
						contract.Id),
					storedContent.Length));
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
					principal?.FindFirstValue(
						AppClaimTypes.Subject),
					out userId)
				&&
				Guid.TryParse(
					principal?.FindFirstValue(
						AppClaimTypes.TenantId),
					out tenantId);
		}

		private static string GetLifecycleStatus(
			DateTimeOffset startsAt,
			DateTimeOffset endsAt,
			DateTimeOffset now)
		{
			if(now < startsAt)
			{
				return ContractLifecycleStatuses.Upcoming;
			}

			if(now >= endsAt)
			{
				return ContractLifecycleStatuses.Expired;
			}

			return ContractLifecycleStatuses.Active;
		}

		private static bool IsAllowedContentType(
			string? contentType)
		{
			return contentType is
				"application/pdf" or
				"image/jpeg" or
				"image/png";
		}

		private static string CreateSafeFileName(
			string? originalFileName,
			Guid contractId)
		{
			var fileName = Path.GetFileName(
				originalFileName ?? string.Empty);

			var safeFileName = new string(
				fileName
					.Where(character => !char.IsControl(character))
					.ToArray())
				.Trim();

			return string.IsNullOrWhiteSpace(safeFileName)
				? $"contract-{contractId:N}"
				: safeFileName;
		}
	}
}
