using System.Data.Common;
using System.Security.Claims;
using System.Text.Json;
using EzCondo.BackEndServer.Contracts.Payrolls;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaNotification;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Infrastructure.Notifications;
using Microsoft.EntityFrameworkCore;

namespace EzCondo.BackEndServer.Services.Payrolls;

public sealed class StaffPayrollConfirmationService(
	ApplicationDbContext dbcontext,
	IHttpContextAccessor httpContextAccessor,
	INotificationService notificationService,
	ILogger<StaffPayrollConfirmationService> logger)
	: IStaffPayrollConfirmationService
{
	public async Task<StaffPayrollConfirmationResult> ConfirmOwnAsync(
		Guid payrollDetailId,
		ConfirmOwnPayrollRequest request,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(request);

		if (payrollDetailId == Guid.Empty ||
			request.ExpectedPayrollVersion < 1)
		{
			return StaffPayrollConfirmationResult.Failed(
				StaffPayrollConfirmationFailure.InvalidRequest);
		}

		if (!TryGetTenantIdentity(out var userId, out var tenantId))
		{
			return StaffPayrollConfirmationResult.Failed(
				StaffPayrollConfirmationFailure.InvalidIdentity);
		}

		try
		{
			var staffIdentity = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.Id == userId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active)
				.AnyAsync(x => dbcontext.UserRoles.Any(role =>
					role.UserId == x.Id &&
					role.TenantId == tenantId &&
					role.Scope == RoleScopeEnum.Tenant &&
					role.RevokedAt == null &&
					!role.Role.IsDeleted &&
					role.Role.Scope == RoleScopeEnum.Tenant &&
					role.Role.TenantId == tenantId &&
					role.Role.Code == "STAFF"),
					cancellationToken);

			if (!staffIdentity)
			{
				return StaffPayrollConfirmationResult.Failed(
					StaffPayrollConfirmationFailure.Forbidden);
			}

			var tenantOperational = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == tenantId &&
					(x.Status == TenantStatusEnum.Trial ||
					 x.Status == TenantStatusEnum.Active),
					cancellationToken);

			if (!tenantOperational)
			{
				return StaffPayrollConfirmationResult.Failed(
					StaffPayrollConfirmationFailure.TenantNotOperational);
			}

			var detail = await dbcontext.PayrollDetails
				.Include(x => x.Payroll)
				.SingleOrDefaultAsync(x =>
					x.Id == payrollDetailId &&
					x.TenantId == tenantId &&
					x.StaffReceive == userId &&
					x.Payroll.TenantId == tenantId &&
					!x.Payroll.IsDeleted,
					cancellationToken);

			if (detail is null)
			{
				return StaffPayrollConfirmationResult.Failed(
					StaffPayrollConfirmationFailure.NotFound);
			}

			// A retry after a successful request is safe and does not create
			// another version or notification.
			if (detail.Status == PayrollDetailStatusEnum.EmployeeConfirmed)
			{
				return StaffPayrollConfirmationResult.Success(
					new PayrollDetailConfirmedResponse(
						detail.PayrollId,
						detail.Id,
						detail.Status.ToString(),
						detail.Payroll.Version,
						detail.EmployeeConfirmedAt ??
							detail.Payroll.UpdatedAt ??
							DateTimeOffset.UtcNow));
			}

			if (detail.Payroll.Status != PayrollStatusEnum.Draft ||
				detail.Status != PayrollDetailStatusEnum.EmployeeReview)
			{
				return StaffPayrollConfirmationResult.Failed(
					StaffPayrollConfirmationFailure.NotReviewable);
			}

			if (detail.Payroll.Version != request.ExpectedPayrollVersion)
			{
				return StaffPayrollConfirmationResult.Failed(
					StaffPayrollConfirmationFailure.VersionConflict);
			}

			var confirmedAt = DateTimeOffset.UtcNow;
			await using var transaction = await dbcontext.Database
				.BeginTransactionAsync(cancellationToken);

			try
			{
				detail.Status = PayrollDetailStatusEnum.EmployeeConfirmed;
				detail.EmployeeConfirmedBy = userId;
				detail.EmployeeConfirmedAt = confirmedAt;
				detail.Payroll.Version++;
				detail.Payroll.UpdatedAt = confirmedAt;

				var payload = JsonSerializer.SerializeToDocument(
					new
					{
						PayrollId = detail.PayrollId,
						PayrollDetailId = detail.Id,
						StaffId = userId,
						PayrollVersion = detail.Payroll.Version,
						ConfirmedAt = confirmedAt
					});

				notificationService.Add(new Notification
				{
					Id = Guid.NewGuid(),
					TenantId = tenantId,
					RecipientUserId = detail.Payroll.CreatedBy,
					ActorUserId = userId,
					Scope = NotificationScope.Tenant,
					Type = NotificationTypes.PayrollEmployeeConfirmed,
					Title = "Nhân viên đã xác nhận bảng lương",
					Body = $"Bảng lương tháng {detail.Payroll.PayrollMonth:MM/yyyy} " +
						$"của {detail.StaffFullNameSnapshot} đã được xác nhận.",
					PayloadJson = payload,
					ReferenceType = "payroll_detail",
					ReferenceId = detail.Id,
					IdempotencyKey = $"payroll-detail:{detail.Id}:confirmed:{detail.Payroll.Version}",
					CreatedAt = confirmedAt
				});

				await dbcontext.SaveChangesAsync(cancellationToken);
				await transaction.CommitAsync(cancellationToken);

				return StaffPayrollConfirmationResult.Success(
					new PayrollDetailConfirmedResponse(
						detail.PayrollId,
						detail.Id,
						detail.Status.ToString(),
						detail.Payroll.Version,
						confirmedAt));
			}
			catch (DbUpdateConcurrencyException ex)
			{
				await transaction.RollbackAsync(CancellationToken.None);
				logger.LogWarning(
					ex,
					"Xung đột phiên bản khi nhân viên {UserId} xác nhận chi tiết bảng lương {PayrollDetailId}.",
					userId,
					payrollDetailId);

				return StaffPayrollConfirmationResult.Failed(
					StaffPayrollConfirmationFailure.VersionConflict);
			}
			catch (DbUpdateException ex)
			{
				await transaction.RollbackAsync(CancellationToken.None);
				logger.LogError(
					ex,
					"Không thể lưu xác nhận bảng lương {PayrollDetailId} của nhân viên {UserId}.",
					payrollDetailId,
					userId);

				return StaffPayrollConfirmationResult.Failed(
					StaffPayrollConfirmationFailure.PersistenceFailure);
			}
		}
		catch (DbException ex)
		{
			logger.LogError(
				ex,
				"Không thể xác nhận bảng lương {PayrollDetailId} của nhân viên {UserId}.",
				payrollDetailId,
				userId);

			return StaffPayrollConfirmationResult.Failed(
				StaffPayrollConfirmationFailure.PersistenceFailure);
		}
	}

	private bool TryGetTenantIdentity(
		out Guid userId,
		out Guid tenantId)
	{
		userId = Guid.Empty;
		tenantId = Guid.Empty;

		var principal = httpContextAccessor.HttpContext?.User;
		return
			Guid.TryParse(
				principal?.FindFirstValue(AppClaimTypes.Subject),
				out userId) &&
			Guid.TryParse(
				principal?.FindFirstValue(AppClaimTypes.TenantId),
				out tenantId);
	}
}
