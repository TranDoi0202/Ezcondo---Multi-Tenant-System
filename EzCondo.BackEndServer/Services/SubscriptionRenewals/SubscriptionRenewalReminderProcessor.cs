using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Subscriptions.Options;
using EzCondo.BackEndServer.Infrastructure.Subscriptions;
using EzCondo.BackEndServer.Infrastructure.Notifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

using EzCondo.BackEndServer.Data.Entities.SchemaNotification;
using System.Globalization;
using System.Text.Json;

namespace EzCondo.BackEndServer.Services.SubscriptionRenewals
{
	public sealed class SubscriptionRenewalReminderProcessor(
		ApplicationDbContext dbcontext,
		TimeProvider timeProvider,
		IOptions<SubscriptionRenewalReminderOptions> optionsAccessor,
		ITenantBackgroundJobCoordinator jobCoordinator,
		ILogger<SubscriptionRenewalReminderProcessor> logger)
		: ISubscriptionRenewalReminderProcessor
	{
		private const string RenewalPeriodUniqueIndex = 
			"ux_subscription_renewal_requests_period";

		private const string NotificationTenantIdempotencyIndex =
			"ux_notifications_tenant_idempotency";

		private static readonly TimeSpan VietnamUtcOffset = TimeSpan.FromHours(7);

		public async Task<SubscriptionRenewalReminderRunResult> ProcessAsync(
			CancellationToken cancellationToken = default)
		{
			var options = optionsAccessor.Value;

			var now = timeProvider.GetUtcNow();
			
			var vietnamNow = now.ToOffset(VietnamUtcOffset);

			var today = DateOnly.FromDateTime(vietnamNow.DateTime);

			var lookupUntil = today
				.AddMonths(options.PaidReminderMonths)
				.AddDays(7);

			var potentialSubscriptions =
				await dbcontext.Subscriptions
					.AsNoTracking()
					.Where(x =>
						(
							x.Status == SubscriptionStatusEnum.Trial ||
							x.Status == SubscriptionStatusEnum.Active)
						&&
						x.EndsAt > today &&
						x.EndsAt <= lookupUntil)
					.Select(x => new
					{
						SubscriptionId = x.Id,
						x.TenantId,
						SubscriptionStatus = x.Status,
						x.EndsAt,
						TenantStatus = x.Tenant.Status,
						TenantCode = x.Tenant.Code
					})
					.ToListAsync(cancellationToken);

			var eligibleSubscriptions = new List<RenewalCandidate>();

			var skippedStateCount = 0;

			foreach(var subscription in potentialSubscriptions)
			{
				if(jobCoordinator.IsStopped(subscription.TenantId))
				{
					skippedStateCount++;

					logger.LogInformation(
						"Bỏ qua reminder của tenant {TenantCode} vì job tenant đã bị dừng.",
						subscription.TenantCode);

					continue;
				}

				var reminder = subscription.SubscriptionStatus switch
				{
					SubscriptionStatusEnum.Trial =>
						subscription.EndsAt.AddDays(
							-options.TrialReminderDays),

					SubscriptionStatusEnum.Active =>
						subscription.EndsAt.AddMonths(
							-options.PaidReminderMonths),

					_ => throw new InvalidOperationException(
						"subscription không thuộc trạng thái được worker hỗ trợ.")
				};

				if(today < reminder)
				{
					continue;
				}

				if(subscription.TenantStatus == TenantStatusEnum.Suspended)
				{
					skippedStateCount++;

					logger.LogInformation(
						"Bỏ qua reminder của tenant {TenantCode} vì tenant đang bị tạm ngưng.",
						subscription.TenantCode);

					continue;
				}

				var expectedTenantStatus = 
						subscription.SubscriptionStatus ==
						SubscriptionStatusEnum.Trial
						? TenantStatusEnum.Trial
						: TenantStatusEnum.Active;

				if (subscription.TenantStatus != expectedTenantStatus)
				{
					skippedStateCount++;

					logger.LogWarning(
						"Bỏ qua reminder do trạng thái không đồng bộ." +
						" Tenant {TenantCode}: {TenantStatus}; " +
						"Subscription {SubscriptionId}: " +
						"{SubscriptionStatus}.",
						subscription.TenantCode,
						subscription.TenantStatus,
						subscription.SubscriptionId,
						subscription.SubscriptionStatus);

					continue;
				}

				eligibleSubscriptions.Add(
					new RenewalCandidate(
						subscription.SubscriptionId,
						subscription.TenantId,
						subscription.SubscriptionStatus,
						subscription.EndsAt,
						subscription.TenantCode));
			}

			if(eligibleSubscriptions.Count == 0)
			{
				return new(
					potentialSubscriptions.Count,
					0,
					0,
					0,
					skippedStateCount,
					0);
			}

			var subscriptionIds = eligibleSubscriptions
				.Select(x => x.SubscriptionId)
				.ToArray();

			var existingRequests =
				await dbcontext.SubscriptionRenewalRequests
					.AsNoTracking()
					.Where(x =>
						subscriptionIds.Contains(
							x.SubscriptionId))
					.Select(x => new
					{
						x.SubscriptionId,
						x.CurrentEndsAtSnapshot
					})
					.ToListAsync(cancellationToken);

			var existingKeys = existingRequests
				.Select(x => (
					x.SubscriptionId,
					x.CurrentEndsAtSnapshot))
				.ToHashSet();

			var candidatesToCreate = eligibleSubscriptions
				.Where(x =>
					!existingKeys.Contains((
						x.SubscriptionId,
						x.EndsAt)))
				.ToList();

			var alreadyExistsCount =
				eligibleSubscriptions.Count - candidatesToCreate.Count;

			var candidateTenantIds = eligibleSubscriptions
				.Select(x => x.TenantId)
				.Distinct()
				.ToArray();

			var activeTenantAdminRecipients =
				await dbcontext.UserRoles
					.AsNoTracking()
					.Where(x =>
						x.Scope == RoleScopeEnum.Tenant &&
						x.TenantId.HasValue &&
						candidateTenantIds.Contains(x.TenantId.Value) &&
						x.RevokedAt == null &&
						x.Role.Scope == RoleScopeEnum.Tenant &&
						!x.Role.IsDeleted &&
						x.Role.Code == DbInitializer.TenantAdminRoleCode &&
						x.Role.TenantId == x.TenantId &&
						!x.User.IsDeleted &&
						x.User.Status == UserStatusEnum.Active &&
						x.User.EmailConfirmed &&
						x.User.TenantId == x.TenantId)
					.Select(x => new
					{
						TenantId = x.TenantId!.Value,
						UserId = x.UserId
					})
					.Distinct()
					.ToListAsync(cancellationToken);

			var recipientsByTenant = activeTenantAdminRecipients
				.GroupBy(x => x.TenantId)
				.ToDictionary(
					x => x.Key,
					x => x.Select(y => y.UserId).ToArray());

			var createdCount = 0;

			var missingTenantAdminCount = 0;

			var notificationCreatedCount = 0;

			foreach(var candidate in candidatesToCreate)
			{
				var renewalRequest = new SubscriptionRenewalRequest
				{
					Id = Guid.NewGuid(),
					TenantId = candidate.TenantId,
					SubscriptionId = candidate.SubscriptionId,
					CurrentEndsAtSnapshot = candidate.EndsAt,
					Status = SubscriptionRenewalRequestStatus.AwaitingTenantDecision,
					CreatedAt = now
				};

				var recipientIds = recipientsByTenant.TryGetValue(
					candidate.TenantId,
					out var recipients)
					? recipients
					: Array.Empty<Guid>();

				var notifications = recipientIds
					.Select(recipientId =>
						CreateRenewalNotification(
							renewalRequest,
							candidate.SubscriptionStatus,
							candidate.TenantCode,
							recipientId,
							now))
					.ToArray();

				await using var transaction = await dbcontext.Database
					.BeginTransactionAsync(cancellationToken);

				dbcontext.SubscriptionRenewalRequests.Add(renewalRequest);
				dbcontext.Notifications.AddRange(notifications);

				try
				{
					await dbcontext.SaveChangesAsync(cancellationToken);
					await transaction.CommitAsync(cancellationToken);

					createdCount++;
					notificationCreatedCount += notifications.Length;
				}
				catch(DbUpdateException exception)
					when (IsDuplicatePeriod(exception))
				{
					await transaction.RollbackAsync(cancellationToken);
					dbcontext.Entry(renewalRequest).State = EntityState.Detached;

					foreach(var notification in notifications)
					{
						dbcontext.Entry(notification).State = EntityState.Detached;
					}

					alreadyExistsCount++;

					continue;
				}

				if (notifications.Length == 0)
				{
					missingTenantAdminCount++;

					logger.LogWarning(
						"Đã tạo yêu cầu gia hạn cho tenant " +
						"{TenantCode}, nhưng tenant chưa có " +
						"TENANT_ADMIN đang hoạt động.",
						candidate.TenantCode);
				}
			}

			// Bù lại notification cho các renewal request đã được tạo ở lần chạy
			// trước nhưng lúc đó tenant chưa có Tenant Admin hoạt động.
			notificationCreatedCount += await EnsurePendingRenewalNotificationsAsync(
				candidateTenantIds,
				recipientsByTenant,
				now,
				cancellationToken);

			logger.LogInformation(
				"Đã tạo {NotificationCount} thông báo gia hạn trong lần chạy worker.",
				notificationCreatedCount);

			return new(
				potentialSubscriptions.Count,
				eligibleSubscriptions.Count,
				createdCount,
				alreadyExistsCount,
				skippedStateCount,
				missingTenantAdminCount);
		}

		private static bool IsDuplicatePeriod(DbUpdateException exception)
		{
			return exception.InnerException is PostgresException
			{
				SqlState: PostgresErrorCodes.UniqueViolation,
				ConstraintName: RenewalPeriodUniqueIndex
			};
		}

		private async Task<int> EnsurePendingRenewalNotificationsAsync(
			IReadOnlyCollection<Guid> tenantIds,
			IReadOnlyDictionary<Guid, Guid[]> recipientsByTenant,
			DateTimeOffset now,
			CancellationToken cancellationToken)
		{
			if(tenantIds.Count == 0 || recipientsByTenant.Count == 0)
			{
				return 0;
			}

			var pendingRenewals = await dbcontext.SubscriptionRenewalRequests
				.AsNoTracking()
				.Where(x =>
					tenantIds.Contains(x.TenantId) &&
					x.Status == SubscriptionRenewalRequestStatus.AwaitingTenantDecision)
				.Select(x => new PendingRenewalNotificationRow(
					x.Id,
					x.TenantId,
					x.SubscriptionId,
					x.Subscription.Status,
					x.CurrentEndsAtSnapshot,
					x.Tenant.Code))
				.ToListAsync(cancellationToken);

			var createdCount = 0;

			foreach(var renewal in pendingRenewals)
			{
				if(!recipientsByTenant.TryGetValue(
					renewal.TenantId,
					out var recipientIds))
				{
					continue;
				}

				foreach(var recipientId in recipientIds)
				{
					var idempotencyKey = BuildNotificationIdempotencyKey(
						renewal.RenewalRequestId,
						recipientId);

					var exists = await dbcontext.Notifications
						.AsNoTracking()
						.AnyAsync(x =>
							x.TenantId == renewal.TenantId &&
							x.RecipientUserId == recipientId &&
							x.Type == NotificationTypes.SubscriptionExpiring &&
							x.IdempotencyKey == idempotencyKey,
							cancellationToken);

					if(exists)
					{
						continue;
					}

					var notification = CreateRenewalNotification(
						renewal.RenewalRequestId,
						renewal.TenantId,
						renewal.SubscriptionId,
						renewal.SubscriptionStatus,
						renewal.CurrentEndsAt,
						renewal.TenantCode,
						recipientId,
						now);

					dbcontext.Notifications.Add(notification);

					try
					{
						await dbcontext.SaveChangesAsync(cancellationToken);
						createdCount++;
					}
					catch(DbUpdateException exception)
						when(IsDuplicateNotification(exception))
					{
						dbcontext.Entry(notification).State = EntityState.Detached;
					}
				}
			}

			return createdCount;
		}

		private static Notification CreateRenewalNotification(
			SubscriptionRenewalRequest renewalRequest,
			SubscriptionStatusEnum subscriptionStatus,
			string tenantCode,
			Guid recipientUserId,
			DateTimeOffset createdAt)
		{
			return CreateRenewalNotification(
				renewalRequest.Id,
				renewalRequest.TenantId,
				renewalRequest.SubscriptionId,
				subscriptionStatus,
				renewalRequest.CurrentEndsAtSnapshot,
				tenantCode,
				recipientUserId,
				createdAt);
		}

		private static Notification CreateRenewalNotification(
			Guid renewalRequestId,
			Guid tenantId,
			Guid subscriptionId,
			SubscriptionStatusEnum subscriptionStatus,
			DateOnly currentEndsAt,
			string tenantCode,
			Guid recipientUserId,
			DateTimeOffset createdAt)
		{
			var canDecline = subscriptionStatus == SubscriptionStatusEnum.Active;
			var statusText = subscriptionStatus == SubscriptionStatusEnum.Trial
				? "gói dùng thử"
				: "gói dịch vụ";

			return new Notification
			{
				Id = Guid.NewGuid(),
				TenantId = tenantId,
				RecipientUserId = recipientUserId,
				Scope = NotificationScope.Tenant,
				Type = NotificationTypes.SubscriptionExpiring,
				Title = subscriptionStatus == SubscriptionStatusEnum.Trial
					? "Gói dùng thử sắp hết hạn"
					: "Gói dịch vụ sắp hết hạn",
				Body = canDecline
					? $"{statusText} của {tenantCode} sẽ hết hạn ngày " +
						$"{currentEndsAt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}. " +
						"Bạn có thể gia hạn hoặc từ chối gia hạn."
					: $"{statusText} của {tenantCode} sẽ hết hạn ngày " +
						$"{currentEndsAt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}. " +
						"Vui lòng xác nhận gia hạn.",
				PayloadJson = JsonSerializer.SerializeToDocument(new
				{
					renewalRequestId,
					subscriptionId,
					tenantId,
					subscriptionStatus = subscriptionStatus.ToString(),
					currentEndsAt,
					canDecline
				}),
				ReferenceType = "subscription_renewal_request",
				ReferenceId = renewalRequestId,
				IdempotencyKey = BuildNotificationIdempotencyKey(
					renewalRequestId,
					recipientUserId),
				CreatedAt = createdAt
			};
		}

		private static string BuildNotificationIdempotencyKey(
			Guid renewalRequestId,
			Guid recipientUserId) =>
			$"subscription-renewal:{renewalRequestId}:recipient:{recipientUserId}";

		private static bool IsDuplicateNotification(
			DbUpdateException exception)
		{
			return exception.InnerException is PostgresException
			{
				SqlState: PostgresErrorCodes.UniqueViolation,
				ConstraintName: NotificationTenantIdempotencyIndex
			};
		}

		private sealed record PendingRenewalNotificationRow(
			Guid RenewalRequestId,
			Guid TenantId,
			Guid SubscriptionId,
			SubscriptionStatusEnum SubscriptionStatus,
			DateOnly CurrentEndsAt,
			string TenantCode);

		private sealed record RenewalCandidate(
			Guid SubscriptionId,
			Guid TenantId,
			SubscriptionStatusEnum SubscriptionStatus,
			DateOnly EndsAt,
			string TenantCode
			);
	}
}
