using EzCondo.BackEndServer.Contracts.TenantServices;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Services.AccountInvitations;
using EzCondo.BackEndServer.Services.TenantInvoices;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data.Common;

namespace EzCondo.BackEndServer.Services.TenantServices
{
	public sealed class TenantServiceManagementService(
		ApplicationDbContext dbcontext,
		ICurrentIdentityContext currentIdentityContext,
		TimeProvider timeProvider,
		ILogger<TenantServiceManagementService> logger)
		: ITenantServiceManagementService
	{
		public async Task<CreateTenantServiceResult> CreateAsync(
			CreateTenantServiceRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			CurrentIdentity identity;

			try
			{
				identity = currentIdentityContext.GetRequired();
			}
			catch(UnauthorizedAccessException ex)
			{
				logger.LogWarning(
					ex,
					"Không xác định được danh tính khi tạo dịch vụ.");

				return CreateTenantServiceResult.Failed(
					CreateTenantServiceFailure.InvalidIdentity);
			}

			if(identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is not Guid tenantId)
			{
				return CreateTenantServiceResult.Failed(
					CreateTenantServiceFailure.InvalidIdentity);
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
				return CreateTenantServiceResult.Failed(
					CreateTenantServiceFailure.InvalidIdentity);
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
				return CreateTenantServiceResult.Failed(
					CreateTenantServiceFailure.TenantNotOperational);
			}

			var code = request.Code?.Trim().ToUpperInvariant();

			var name = request.Name?.Trim();

			var description = request.Description?.Trim();

			if(string.IsNullOrWhiteSpace(code) ||
				code.Length > 50 ||
				!IsValidCode(code))
			{
				return CreateTenantServiceResult.Failed(
					CreateTenantServiceFailure.InvalidCode);
			}

			if(string.IsNullOrWhiteSpace(name) ||
				name.Length > 150)
			{
				return CreateTenantServiceResult.Failed(
					CreateTenantServiceFailure.InvalidName);
			}

			if(description is not null &&
				description.Length > 1000)
			{
				return CreateTenantServiceResult.Failed(
					CreateTenantServiceFailure.InvalidDescription);
			}

			if(request.Price < 0)
			{
				return CreateTenantServiceResult.Failed(
					CreateTenantServiceFailure.InvalidPrice);
			}

			var fixedServiceCode = 
				TenantInvoiceServiceCodes.RequiredCodes.Contains(code);

			if (fixedServiceCode)
			{
				return CreateTenantServiceResult.Failed(
					CreateTenantServiceFailure.FixedChargeNotAllowed);
			}

			var duplicateCode = await dbcontext.Services
				.AsNoTracking()
				.AnyAsync(x =>
					x.TenantId == tenantId &&
					x.Code == code,
				cancellationToken);

			if (duplicateCode)
			{
				return CreateTenantServiceResult.Failed(
					CreateTenantServiceFailure.DuplicateCode);
			}

			var now = timeProvider.GetUtcNow();

			var service = new Service
			{
				Id = Guid.NewGuid(),
				TenantId = tenantId,
				Code = code,
				Name = name,
				Description = description,
				Price = decimal.Round(
					request.Price,
					2,
					MidpointRounding.AwayFromZero),
				Kind = ServiceKindEnum.OptionalFacility,
				Status = ServiceStatusEnum.Active,
				CreatedByManager = identity.UserId,
				IsDeleted = false,
				CreatedAt = now
			};

			dbcontext.Services.Add(service);

			try
			{
				await dbcontext.SaveChangesAsync(cancellationToken);
			}
			catch(DbUpdateException ex)
				when(ex.InnerException is PostgresException postgres &&
					postgres.SqlState == PostgresErrorCodes.UniqueViolation &&
					postgres.ConstraintName == "ix_services_tenant_id_code")
			{
				logger.LogWarning(
					ex,
					"Mã dịch vụ {ServiceCode} đã tồn tại trong chung cư {tenantId}.",
					code,
					tenantId);

				return CreateTenantServiceResult.Failed(
					CreateTenantServiceFailure.DuplicateCode);
			}
			catch(DbUpdateException ex)
			{
				logger.LogError(
					ex,
					"Lỗi cơ sử dữ liệu khi tạo dịch vụ {ServiceCode} " +
						"cho chung cư {TenantId}.",
					code,
					tenantId);

				return CreateTenantServiceResult.Failed(
					CreateTenantServiceFailure.PersistenceFailure);
			}

			var response = new TenantServiceResponse(
				service.Id,
				service.TenantId,
				service.Code,
				service.Name,
				service.Description,
				service.Price,
				service.Kind,
				service.Status,
				service.CreatedAt);

			return CreateTenantServiceResult.Success(response);
		}

		public async Task<UpdateTenantServiceResult> UpdateAsync(
			Guid serviceId, 
			UpdateTenantServiceRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if(serviceId == Guid.Empty)
			{
				return UpdateTenantServiceResult.Failed(
					UpdateTenantServiceFailure.ServiceNotFound);
			}

			CurrentIdentity identity;

			try
			{
				identity = currentIdentityContext.GetRequired();
			}
			catch(UnauthorizedAccessException ex)
			{
				logger.LogWarning(
					ex,
					"Không xác định được danh tính khi cập nhật dịch vụ.");

				return UpdateTenantServiceResult.Failed(
					UpdateTenantServiceFailure.InvalidIdentity);
			}

			if(identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is not Guid tenantId)
			{
				return UpdateTenantServiceResult.Failed(
					UpdateTenantServiceFailure.InvalidIdentity);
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
				return UpdateTenantServiceResult.Failed(
					UpdateTenantServiceFailure.InvalidIdentity);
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
				return UpdateTenantServiceResult.Failed(
					UpdateTenantServiceFailure.TenantNotOperational);
			}

			var service = await dbcontext.Services
				.SingleOrDefaultAsync(x =>
					x.Id == serviceId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
				cancellationToken);

			if(service is null)
			{
				return UpdateTenantServiceResult.Failed(
					UpdateTenantServiceFailure.ServiceNotFound);
			}

			if(service.Kind == ServiceKindEnum.FixedCharge)
			{
				return UpdateTenantServiceResult.Failed(
					UpdateTenantServiceFailure.FixedChargeNotAllowed);
			}

			var name = request.Name?.Trim();

			if(string.IsNullOrWhiteSpace(name) ||
				name.Length > 150)
			{
				return UpdateTenantServiceResult.Failed(
					UpdateTenantServiceFailure.InvalidName);
			}

			var description = request.Description?.Trim();

			if(description is not null &&
				description.Length > 1000)
			{
				return UpdateTenantServiceResult.Failed(
					UpdateTenantServiceFailure.InvalidDescription);
			}

			if(request.Price < 0)
			{
				return UpdateTenantServiceResult.Failed(
					UpdateTenantServiceFailure.InvalidPrice);
			}

			service.Name = name;
			service.Description = string.IsNullOrWhiteSpace(description)
				? null
				: description;

			service.Price = decimal.Round(
				request.Price,
				2,
				MidpointRounding.AwayFromZero);

			service.UpdatedByManager = identity.UserId;
			service.UpdatedAt = timeProvider.GetUtcNow();

			try
			{
				await dbcontext.SaveChangesAsync(cancellationToken);
			}
			catch(DbUpdateException ex)
			{
				logger.LogError(
					ex,
					"Lỗi cơ sở dữ liệu khi cập nhật dịch vụ {ServiceId} " +
					"của chung cư {TenantId}.",
					serviceId,
					tenantId);

				return UpdateTenantServiceResult.Failed(
					UpdateTenantServiceFailure.PersistenceFailure);
			}

			var response = new UpdateTenantServiceResponse(
				service.Id,
				service.TenantId,
				service.Code,
				service.Name,
				service.Description,
				service.Price,
				service.Kind,
				service.Status,
				service.CreatedAt,
				service.UpdatedAt);

			return UpdateTenantServiceResult.Success(response);
		}

		public async Task<GetTenantServiceListResult> GetListAsync(
			GetTenantServiceListRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			var search = request.Search?.Trim();

			if(search is not null &&
				search.Length > 100)
			{
				return GetTenantServiceListResult.Failed(
					GetTenantServiceListFailure.InvalidSearch);
			}

			if(request.Page < 1 ||
				request.Page > 100_000 ||
				request.PageSize < 1 ||
				request.PageSize > 100)
			{
				return GetTenantServiceListResult.Failed(
					GetTenantServiceListFailure.InvalidPaging);
			}

			if(request.Kind is ServiceKindEnum kind &&
				!Enum.IsDefined(kind))
			{
				return GetTenantServiceListResult.Failed(
					GetTenantServiceListFailure.InvalidFilter);
			}

			if(request.Status is ServiceStatusEnum status &&
				!Enum.IsDefined(status))
			{
				return GetTenantServiceListResult.Failed(
					GetTenantServiceListFailure.InvalidFilter);
			}

			CurrentIdentity identity;

			try
			{
				identity = currentIdentityContext.GetRequired();
			}
			catch(UnauthorizedAccessException ex)
			{
				logger.LogWarning(
					ex,
					"Không được xác định danh tính khi xem danh sách dịch vụ.");

				return GetTenantServiceListResult.Failed(
					GetTenantServiceListFailure.InvalidIdentity);
			}

			if(identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is not Guid tenantId)
			{
				return GetTenantServiceListResult.Failed(
					GetTenantServiceListFailure.InvalidIdentity);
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
				return GetTenantServiceListResult.Failed(
					GetTenantServiceListFailure.InvalidIdentity);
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
				return GetTenantServiceListResult.Failed(
					GetTenantServiceListFailure.TenatNotOperational);
			}

			var query = dbcontext.Services
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted);

			if (!string.IsNullOrWhiteSpace(search))
			{
				var pattern = $"%{search}%";

				query = query.Where(x =>
					EF.Functions.ILike(x.Code, pattern) ||
					EF.Functions.ILike(x.Name, pattern));
			}

			if(request.Kind is ServiceKindEnum serviceKind)
			{
				query = query.Where(x => x.Kind == serviceKind);
			}

			if(request.Status is ServiceStatusEnum serviceStatus)
			{
				query = query.Where(x => x.Status == serviceStatus);
			}

			try
			{
				var totalCount = await query.CountAsync(cancellationToken);

				var skip = (request.Page - 1) * request.PageSize;

				var items = await query
					.OrderBy(x => x.Name)
					.ThenBy(x => x.Id)
					.Skip(skip)
					.Take(request.PageSize)
					.Select(x => new TenantServiceListItemResponse(
						x.Id,
						x.TenantId,
						x.Code,
						x.Name,
						x.Description,
						x.Price,
						x.Kind,
						x.Status,
						x.CreatedAt,
						x.UpdatedAt))
					.ToListAsync(cancellationToken);

				var totalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize);

				return GetTenantServiceListResult.Success(
					new TenantServiceListResponse(
						items,
						request.Page,
						request.PageSize,
						totalCount,
						totalPages));
			}
			catch(DbException ex)
			{
				logger.LogError(
					ex,
					"Lỗi cơ sở dữ liệu khi đọc danh sách dịch vụ của chung cư {TenantId}.",
					tenantId);

				return GetTenantServiceListResult.Failed(
					GetTenantServiceListFailure.PersistenceFailure);
			}
		}

		private static bool IsValidCode(string code)
		{
			foreach(var character in code)
			{
				if(!char.IsAsciiLetterOrDigit(character) &&
					character != '_')
				{
					return false;
				}
			}

			return true;
		}
	}
}
