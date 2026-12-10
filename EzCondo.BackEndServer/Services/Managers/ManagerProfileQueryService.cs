using EzCondo.BackEndServer.Contracts.Managers;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace EzCondo.BackEndServer.Services.Managers
{
	public sealed class ManagerProfileQueryService(
		ApplicationDbContext dbContext,
		ICurrentIdentityContext currentIdentityContext,
		ILogger<ManagerProfileQueryService> logger)
		: IManagerProfileQueryService
	{
		public async Task<ManagerProfileReadResult> GetAsync(
			CancellationToken cancellationToken = default)
		{
			CurrentIdentity identity;

			try
			{
				identity = currentIdentityContext.GetRequired();
			}
			catch (UnauthorizedAccessException ex)
			{
				logger.LogWarning(ex, "Không xác định được danh tính khi đọc thông tin quản lý.");
				return ManagerProfileReadResult.Failed(
					ManagerProfileReadFailure.InvalidIdentity);
			}

			if (identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is not Guid tenantId)
			{
				return ManagerProfileReadResult.Failed(
					ManagerProfileReadFailure.InvalidIdentity);
			}

			try
			{
				var actorIsActiveOwner = await dbContext.Users
					.AsNoTracking()
					.AnyAsync(user =>
						user.Id == identity.UserId &&
						user.TenantId == tenantId &&
						!user.IsDeleted &&
						user.Status == UserStatusEnum.Active &&
						dbContext.UserRoles.Any(userRole =>
							userRole.UserId == user.Id &&
							userRole.TenantId == tenantId &&
							userRole.Scope == RoleScopeEnum.Tenant &&
							userRole.RevokedAt == null &&
							!userRole.Role.IsDeleted &&
							userRole.Role.Scope == RoleScopeEnum.Tenant &&
							userRole.Role.TenantId == tenantId &&
							userRole.Role.Code == DbInitializer.TenantAdminRoleCode),
						cancellationToken);

				if (!actorIsActiveOwner)
				{
					return ManagerProfileReadResult.Failed(
						ManagerProfileReadFailure.ActorNotAllowed);
				}

				var tenantIsOperational = await dbContext.Tenants
					.AsNoTracking()
					.AnyAsync(tenant =>
						tenant.Id == tenantId &&
						(tenant.Status == TenantStatusEnum.Trial ||
						 tenant.Status == TenantStatusEnum.Active),
						cancellationToken);

				if (!tenantIsOperational)
				{
					return ManagerProfileReadResult.Failed(
						ManagerProfileReadFailure.TenantNotOperational);
				}

				var managers = await dbContext.Users
					.AsNoTracking()
					.Where(user =>
						user.TenantId == tenantId &&
						!user.IsDeleted &&
						user.Status != UserStatusEnum.Inviting &&
						dbContext.UserRoles.Any(userRole =>
							userRole.UserId == user.Id &&
							userRole.TenantId == tenantId &&
							userRole.Scope == RoleScopeEnum.Tenant &&
							userRole.RevokedAt == null &&
							!userRole.Role.IsDeleted &&
							userRole.Role.Scope == RoleScopeEnum.Tenant &&
							userRole.Role.TenantId == tenantId &&
							userRole.Role.Code == DbInitializer.ManagerRoleCode))
					.Select(user => new
					{
						user.Id,
						user.TenantId,
						user.FullName,
						user.AvatarUrl,
						user.Email,
						user.PhoneNumber,
						user.DateOfBirth,
						user.CitizenId,
						user.EmployeementContract,
						user.BankName,
						user.BankAccountNumber,
						user.EmailConfirmed,
						user.Status,
						user.StaffStatus,
						user.FirstPasswordSetAt,
						user.CreatedAt,
						user.UpdatedAt
					})
					.OrderBy(user => user.CreatedAt)
					.Take(2)
					.ToListAsync(cancellationToken);

				if (managers.Count == 0)
				{
					return ManagerProfileReadResult.Failed(
						ManagerProfileReadFailure.ManagerNotFound);
				}

				if (managers.Count > 1)
				{
					logger.LogError(
						"Phát hiện nhiều hơn một quản lý đang hoạt động. TenantId={TenantId}",
						tenantId);
					return ManagerProfileReadResult.Failed(
						ManagerProfileReadFailure.DataInconsistent);
				}

				var manager = managers[0];
				var email = manager.Email?.Trim();

				if (string.IsNullOrWhiteSpace(email))
				{
					logger.LogError(
						"Hồ sơ quản lý không có email hợp lệ. UserId={UserId}, TenantId={TenantId}",
						manager.Id,
						tenantId);
					return ManagerProfileReadResult.Failed(
						ManagerProfileReadFailure.PersistenceFailure);
				}

				var invitation = await dbContext.Invitations
					.AsNoTracking()
					.Where(item =>
						item.TenantId == tenantId &&
						item.TargetUserId == manager.Id &&
						!item.IsDeleted &&
						!item.Role.IsDeleted &&
						item.Role.Scope == RoleScopeEnum.Tenant &&
						item.Role.TenantId == tenantId &&
						item.Role.Code == DbInitializer.ManagerRoleCode)
					.OrderByDescending(item => item.CreatedAt)
					.Select(item => new ManagerInvitationSummary(
						item.Id,
						item.Status,
						item.EmailSentAt,
						item.AcceptedAt))
					.FirstOrDefaultAsync(cancellationToken);

				var response = new ManagerProfileDetailResponse(
					ManagerId: manager.Id,
					TenantId: manager.TenantId ?? tenantId,
					RoleCode: DbInitializer.ManagerRoleCode,
					FullName: manager.FullName,
					AvatarUrl: manager.AvatarUrl,
					Email: email,
					PhoneNumber: manager.PhoneNumber,
					DateOfBirth: manager.DateOfBirth,
					CitizenIdMasked: MaskSensitive(manager.CitizenId),
					EmploymentContract: manager.EmployeementContract,
					BankName: manager.BankName,
					BankAccountNumberMasked: MaskSensitive(manager.BankAccountNumber),
					EmailConfirmed: manager.EmailConfirmed,
					UserStatus: manager.Status,
					StaffStatus: manager.StaffStatus,
					FirstPasswordSetAt: manager.FirstPasswordSetAt,
					RequiresPasswordChange: manager.FirstPasswordSetAt is null,
					Invitation: invitation,
					CreatedAt: manager.CreatedAt,
					UpdatedAt: manager.UpdatedAt);

				return ManagerProfileReadResult.Success(response);
			}
			catch (DbException ex)
			{
				logger.LogError(
					ex,
					"Lỗi database khi đọc thông tin quản lý. TenantId={TenantId}",
					tenantId);
				return ManagerProfileReadResult.Failed(
					ManagerProfileReadFailure.PersistenceFailure);
			}
		}

		private static string? MaskSensitive(string? value)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				return null;
			}

			var normalized = value.Trim();
			return normalized.Length <= 4
				? new string('*', normalized.Length)
				: new string('*', normalized.Length - 4) + normalized[^4..];
		}
	}
}
