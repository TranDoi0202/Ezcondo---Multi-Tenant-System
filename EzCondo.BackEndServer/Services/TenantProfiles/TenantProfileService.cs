using EzCondo.BackEndServer.Contracts.TenantProfiles;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace EzCondo.BackEndServer.Services.TenantProfiles
{
	public sealed class TenantProfileService(
		ApplicationDbContext dbcontext,
		ICurrentIdentityContext currentIdentityContext,
		ILogger<TenantProfileService> logger)
		: ITenantProfileService
	{
		public async Task<TenantProfileResult> GetAsync(
			CancellationToken cancellationToken = default)
		{
			CurrentIdentity identity;

			try
			{
				identity = currentIdentityContext.GetRequired();
			}
			catch(UnauthorizedAccessException ex)
			{
				logger.LogWarning(
					ex,
					"Không xác định được danh tính khi đọc hồ sơ cá nhân.");

				return TenantProfileResult.Failed(
					TenantProfileFailure.InvalidIdentity);
			}

			if(identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is not Guid tenantId)
			{
				return TenantProfileResult.Failed(
					TenantProfileFailure.InvalidIdentity);
			}

			try
			{
				var user = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.Id == identity.UserId &&
					x.TenantId == tenantId &&
					!x.IsDeleted)
				.Select(x => new
				{
					x.Id,
					x.FullName,
					x.Email,
					x.PhoneNumber,
					x.AvatarUrl,
					x.DateOfBirth,
					x.CitizenId,
					x.Status,
					x.StaffStatus,
					x.BankName,
					x.BankAccountNumber,
					x.CreatedAt,
					x.UpdatedAt,

					TenantName = x.Tenant!.LegalName,
					TenantAddress = x.Tenant.Address,
					TenantStatus = x.Tenant.Status,

					ApartmentNumber = dbcontext.Apartments
						.Where(a =>
							a.TenantId == tenantId &&
							a.ApartmentRenter == x.Id &&
							!a.IsDeleted)
						.OrderBy(a => a.ApartmentNo)
						.Select(a => a.ApartmentNo)
						.FirstOrDefault()
				})
				.FirstOrDefaultAsync(cancellationToken);

				if (user is null)
				{
					return TenantProfileResult.Failed(
						TenantProfileFailure.UserNotFound);
				}

				if (user.Status != UserStatusEnum.Active)
				{
					return TenantProfileResult.Failed(
						TenantProfileFailure.InvalidIdentity);
				}

				if (user.TenantStatus is not
					(TenantStatusEnum.Trial or
					TenantStatusEnum.Active))
				{
					return TenantProfileResult.Failed(
						TenantProfileFailure.TenantNotOperational);
				}

				var email = user.Email?.Trim();

				if (string.IsNullOrWhiteSpace(email))
				{
					logger.LogError(
						"User tenant không có email hợp lệ. " +
							"UserId={UserId}, TenantId={TenantId}",
						user.Id,
						tenantId);

					return TenantProfileResult.Failed(
						TenantProfileFailure.PersistenceFailure);
				}

				var roleCodes = await dbcontext.UserRoles
					.AsNoTracking()
					.Where(x =>
						x.UserId == identity.UserId &&
						x.TenantId == tenantId &&
						x.Scope == RoleScopeEnum.Tenant &&
						x.RevokedAt == null &&
						!x.Role.IsDeleted &&
						x.Role.Scope == RoleScopeEnum.Tenant &&
						x.Role.TenantId == tenantId)
					.Select(x => x.Role.Code)
					.Distinct()
					.ToListAsync(cancellationToken);

				var validRoleCodes = new HashSet<string>(
					StringComparer.OrdinalIgnoreCase)
					{
						DbInitializer.TenantAdminRoleCode,
						DbInitializer.ManagerRoleCode,
						DbInitializer.StaffRoleCode,
						DbInitializer.ResidentRoleCode
					};

				if (roleCodes.Count == 0 ||
					roleCodes.Any(code => !validRoleCodes.Contains(code)))
				{
					return TenantProfileResult.Failed(
						TenantProfileFailure.InvalidTenantRole);
				}

				var roleSet = roleCodes.ToHashSet(
					StringComparer.OrdinalIgnoreCase);

				var isEmployee =
					roleSet.Contains(DbInitializer.ManagerRoleCode) ||
					roleSet.Contains(DbInitializer.StaffRoleCode);

				var isResident =
					roleSet.Contains(DbInitializer.ResidentRoleCode);

				var response = new TenantProfileResponse(
					UserId: user.Id,
					FullName: user.FullName,
					Email: email,
					PhoneNumber: user.PhoneNumber,
					AvatarUrl: user.AvatarUrl,
					DateOfBirth: user.DateOfBirth,
					CitizenIdMasked: MaskSensitive(user.CitizenId),
					RoleCodes: roleCodes,
					UserStatus: user.Status,
					StaffStatus: isEmployee
						? user.StaffStatus
						: null,
					BankName: isEmployee
						? user.BankName
						: null,
					BankAccountNumberMasked: isEmployee
						? MaskSensitive(user.BankAccountNumber)
						: null,
					TenantName: user.TenantName,
					TenantAddress: user.TenantAddress,
					TenantStatus: user.TenantStatus,
					ApartmentNumber: isResident
						? user.ApartmentNumber
						: null,
					CreatedAt: user.CreatedAt,
					UpdatedAt: user.UpdatedAt);

				return TenantProfileResult.Success(response);
			}
			catch (DbException ex)
			{
				logger.LogError(
					ex,
					"Lỗi database khi đọc hồ sơ cá nhân. " +
					"UserId={UserId}, TenantId={TenantId}",
					identity.UserId,
					tenantId);

				return TenantProfileResult.Failed(
					TenantProfileFailure.PersistenceFailure);
			}
		}

		private static string? MaskSensitive(
			string? value)
		{
			if (string.IsNullOrWhiteSpace(value))
			{
				return null;
			}

			var normalized = value.Trim();

			if(normalized.Length <= 4)
			{
				return new string('*', normalized.Length);
			}

			return new string('*', normalized.Length - 4) + normalized[^4..];
		}
	}
}
