using EzCondo.BackEndServer.Contracts.Staffs;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.Staff
{
	public sealed class StaffStatusService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor,
		TimeProvider timeProvider,
		ILogger<StaffStatusService> logger)
		: IStaffStatusService
	{
		public async Task<StaffStatusUpdateResult> UpdateStatusAsync(
			Guid staffId, 
			UpdateStaffStatusRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if(staffId == Guid.Empty ||
				!request.StaffStatus.HasValue ||
				!Enum.IsDefined(
					typeof(StaffStatusEnum),
					request.StaffStatus.Value))
			{
				return StaffStatusUpdateResult.Failed(
					StaffStatusUpdateFailure.InvalidRequest);
			}

			if(!TryGetTenantIdentity(
				out var currentUserId,
				out var tenantId))
			{
				return StaffStatusUpdateResult.Failed(
					StaffStatusUpdateFailure.InvalidIdentity);
			}

			var currentUserIsActive = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == currentUserId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active,
				cancellationToken);

			if (!currentUserIsActive)
			{
				return StaffStatusUpdateResult.Failed(
					StaffStatusUpdateFailure.InvalidIdentity);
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
				return StaffStatusUpdateResult.Failed(
					StaffStatusUpdateFailure.TenantNotOperational);
			}

			await using var transaction = await dbcontext.Database
				.BeginTransactionAsync(cancellationToken);

			var targetStaff = await dbcontext.Users
				.FirstOrDefaultAsync(user =>
					user.Id == staffId &&
					user.TenantId == tenantId &&
					!user.IsDeleted &&

					dbcontext.UserRoles.Any(userRole =>
						userRole.UserId == user.Id &&
						userRole.TenantId == tenantId &&
						userRole.Scope == RoleScopeEnum.Tenant &&
						userRole.RevokedAt == null &&
						userRole.Role.Scope == RoleScopeEnum.Tenant &&
						userRole.Role.TenantId == tenantId &&
						userRole.Role.Code == DbInitializer.StaffRoleCode &&
						!userRole.Role.IsDeleted),
					cancellationToken);

			if(targetStaff is null)
			{
				return StaffStatusUpdateResult.Failed(
					StaffStatusUpdateFailure.StaffNotFound);
			}

			if(targetStaff.Status == UserStatusEnum.Inviting)
			{
				return StaffStatusUpdateResult.Failed(
					StaffStatusUpdateFailure.StaffAccountInviting);
			}
			
			if(targetStaff.Status == UserStatusEnum.Locked)
			{
				return StaffStatusUpdateResult.Failed(
					StaffStatusUpdateFailure.StaffAccountLocked);
			}
			
			if(targetStaff.Status != UserStatusEnum.Active)
			{
				return StaffStatusUpdateResult.Failed(
					StaffStatusUpdateFailure.StaffAccountLocked);
			}

			var previousStaffStatus = targetStaff.StaffStatus;

			var now = timeProvider.GetUtcNow();

			targetStaff.StaffStatus = request.StaffStatus.Value;

			targetStaff.UpdatedAt = now;

			try
			{
				await dbcontext.SaveChangesAsync(cancellationToken);

				await transaction.CommitAsync(cancellationToken);
			}
			catch(DbUpdateConcurrencyException exception)
			{
				logger.LogWarning(
					exception,
					"Xung đột khi cập nhật StaffStatus. " +
					"TenantId={TenantId}, StaffId={StaffId}",
					tenantId,
					staffId);

				return StaffStatusUpdateResult.Failed(
					StaffStatusUpdateFailure.ConcurrencyConflict);
			}
			catch(DbUpdateException exception)
			{
				logger.LogError(
					exception,
					"Lỗi Database khi cập nhật StaffStatus. " +
					"TenantId={TenantId}, StaffId={StaffId}",
					tenantId,
					staffId);

				return StaffStatusUpdateResult.Failed(
					StaffStatusUpdateFailure.PersistenceFailure);
			}

			return StaffStatusUpdateResult.Success(
				new UpdateStaffStatusResponse(
					targetStaff.Id,
					targetStaff.FullName,
					targetStaff.Status,
					previousStaffStatus,
					targetStaff.StaffStatus!.Value,
					now));
		}

		private bool TryGetTenantIdentity(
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
	}
}
