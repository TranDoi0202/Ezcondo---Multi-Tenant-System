using EzCondo.BackEndServer.Contracts.Complaints;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaNotification;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Infrastructure.Notifications;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;
using System.Text.Json;

namespace EzCondo.BackEndServer.Services.Complaints
{
	public sealed class ComplaintStatusService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor,
		TimeProvider timeProvider,
		INotificationService notificationService)
		: IComplaintStatusService
	{
		public async Task<ComplaintStatusUpdateResult> UpdateStatusAsync(
			Guid complaintId, 
			ComplaintStatusEnum targetStatus, 
			CancellationToken cancellationToken = default)
		{
			if(!TryGetIdentity(
				out var staffId,
				out var tenantId))
			{
				return ComplaintStatusUpdateResult.Failed(
					ComplaintStatusUpdateFailure.InvalidIdentity);
			}

			if (!ComplaintStatusTransitionRules.IsSupportedTarget(targetStatus))
			{
				return ComplaintStatusUpdateResult.Failed(
					ComplaintStatusUpdateFailure.InvalidTransition);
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
				return ComplaintStatusUpdateResult.Failed(
					ComplaintStatusUpdateFailure.TenantNotOperational);
			}

			var staffActive = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == staffId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active,
				cancellationToken);

			if (!staffActive)
			{
				return ComplaintStatusUpdateResult.Failed(
					ComplaintStatusUpdateFailure.InvalidIdentity);
			}

			await using var transaction =
				await dbcontext.Database.BeginTransactionAsync(cancellationToken);

			var complaint = await dbcontext.Complaints
				.FirstOrDefaultAsync(x =>
					x.Id == complaintId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
				cancellationToken);

			if(complaint is null)
			{
				return ComplaintStatusUpdateResult.Failed(
					ComplaintStatusUpdateFailure.ComplaintNotFound);
			}

			var resident = await dbcontext.Users
				.FirstOrDefaultAsync(x =>
					x.Id == complaint.CreatedByResident &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
				cancellationToken);

			if(resident is null)
			{
				return ComplaintStatusUpdateResult.Failed(
					ComplaintStatusUpdateFailure.ResidentNotFound);
			}

			var previousStatus = complaint.Status;

			if(!ComplaintStatusTransitionRules.IsAllowed(
				previousStatus,
				targetStatus))
			{
				return ComplaintStatusUpdateResult.Failed(
					ComplaintStatusUpdateFailure.InvalidTransition);
			}

			var now = timeProvider.GetUtcNow();

			complaint.Status = targetStatus;
			complaint.ReceivedByStaff ??= staffId;
			complaint.ResolvedAt =
				targetStatus == ComplaintStatusEnum.Resolved
					? now
					: null;
			complaint.UpdatedAt = now;

			var payload = JsonSerializer.SerializeToDocument(
				new
				{
					ComplaintId = complaint.Id,
					PreviousStatus = previousStatus.ToString(),
					NewStatus = targetStatus.ToString(),
					UpdatedAt = now
				});

			notificationService.Add(
				new Notification
				{
					Id = Guid.NewGuid(),
					TenantId = tenantId,
					RecipientUserId = resident.Id,
					ActorUserId = staffId,
					Scope = NotificationScope.Tenant,
					Type = NotificationTypes.ComplaintStatusChanged,
					Title = $"Cập nhật khiếu nại: {complaint.Title}",
					Body = $"Khiếu nại của bạn đã chuyển sang trạng thái " + 
						$"{targetStatus}.",
					PayloadJson = payload,
					ReferenceType = "complaint",
					ReferenceId = complaint.Id,
					IdempotencyKey = $"complaint:{complaint.Id}:status:{targetStatus}",
					CreatedAt = now
				});

			try
			{
				await dbcontext.SaveChangesAsync(cancellationToken);
				await transaction.CommitAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException)
			{
				return ComplaintStatusUpdateResult.Failed(
					ComplaintStatusUpdateFailure.ConcurrencyConflict);
			}
			catch(DbUpdateException exception)
				when(exception.InnerException is PostgresException
				{
					SqlState: PostgresErrorCodes.UniqueViolation
				})
			{
				return ComplaintStatusUpdateResult.Failed(
					ComplaintStatusUpdateFailure.ConcurrencyConflict);
			}

			return ComplaintStatusUpdateResult.Success(
				new ComplaintStatusUpdateResponse(
					complaint.Id,
					previousStatus,
					targetStatus,
					now,
					NotificationQueued: true));
		}

		private bool TryGetIdentity(
			out Guid userId,
			out Guid tenantId)
		{
			userId = Guid.Empty;
			tenantId = Guid.Empty;

			var principal = httpContextAccessor.HttpContext?.User;

			return
				Guid.TryParse(principal?.FindFirstValue(
					AppClaimTypes.Subject),
					out userId) &&

				Guid.TryParse(principal?.FindFirstValue(
					AppClaimTypes.TenantId),
					out tenantId);
		}
	}
}
