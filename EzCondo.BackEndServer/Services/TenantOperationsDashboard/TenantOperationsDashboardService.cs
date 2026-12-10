using EzCondo.BackEndServer.Contracts.TenantOperationsDashboard;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaNotification;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace EzCondo.BackEndServer.Services.TenantOperationsDashboard;

public sealed class TenantOperationsDashboardService(
	ApplicationDbContext dbContext,
	ICurrentIdentityContext identityContext,
	TenantDashboardPeriodResolver periodResolver,
	TimeProvider timeProvider,
	IOptions<TenantOperationsDashboardOptions> optionsAccessor,
	ILogger<TenantOperationsDashboardService> logger)
	: ITenantOperationsDashboardService
{
	private const string SnapshotKey = "operations_home";

	private readonly TenantOperationsDashboardOptions options =
		optionsAccessor.Value;

	public async Task<GetTenantOperationsDashboardResult> GetAsync(
		CancellationToken cancellationToken = default)
	{
		CurrentIdentity identity;

		try
		{
			identity = identityContext.GetRequired();
		}
		catch (UnauthorizedAccessException)
		{
			return GetTenantOperationsDashboardResult.Failed(
				GetTenantOperationsDashboardFailure.InvalidIdentity);
		}

		if (identity.Scope != RoleScopeEnum.Tenant ||
			identity.TenantId is null)
		{
			return GetTenantOperationsDashboardResult.Failed(
				GetTenantOperationsDashboardFailure.InvalidIdentity);
		}

		var tenantId = identity.TenantId.Value;
		var now = timeProvider.GetUtcNow();

		var tenant = await dbContext.Tenants
			.AsNoTracking()
			.SingleOrDefaultAsync(
				x => x.Id == tenantId,
				cancellationToken);

		var tenantIsOperational =
			tenant is not null &&
			(
				tenant.Status == TenantStatusEnum.Active ||
				(
					tenant.Status == TenantStatusEnum.Trial &&
					tenant.TrialEndsAt.HasValue &&
					tenant.TrialEndsAt.Value > now
				)
			);

		if (!tenantIsOperational)
		{
			return GetTenantOperationsDashboardResult.Failed(
				GetTenantOperationsDashboardFailure.TenantNotOperational);
		}

		var snapshot = await dbContext
			.TenantOperationsDashboardSnapshots
			.AsNoTracking()
			.SingleOrDefaultAsync(
				x =>
					x.TenantId == tenantId &&
					x.SnapshotKey == SnapshotKey,
				cancellationToken);

		if (snapshot is null)
		{
			var period = periodResolver.GetCurrent();

			return GetTenantOperationsDashboardResult.Success(
				new TenantOperationsDashboardResponse(
					tenantId,
					"initializing",
					null,
					null,
					now.AddMinutes(
						options.RefreshIntervalMinutes),
					"UTC+07:00",
					new TenantDashboardPeriodResponse(
						period.Year,
						period.Quarter,
						period.From,
						period.To),
					null));
		}

		TenantOperationsDashboardSnapshotPayload? payload;

		try
		{
			payload =
				JsonSerializer.Deserialize<
					TenantOperationsDashboardSnapshotPayload>(
					snapshot.PayloadJson);
		}
		catch (JsonException exception)
		{
			logger.LogError(
				exception,
				"Snapshot Dashboard của tenant {TenantId} " +
				"không thể deserialize.",
				tenantId);

			return GetTenantOperationsDashboardResult.Failed(
				GetTenantOperationsDashboardFailure.SnapshotInvalid);
		}

		if (payload is null)
		{
			return GetTenantOperationsDashboardResult.Failed(
				GetTenantOperationsDashboardFailure.SnapshotInvalid);
		}

		var unreadNotifications =
			await dbContext.Notifications
				.AsNoTracking()
				.CountAsync(x =>
					x.TenantId == tenantId &&
					x.RecipientUserId == identity.UserId &&
					x.Scope == NotificationScope.Tenant &&
					x.ReadAt == null,
					cancellationToken);

		var data = new TenantOperationsDashboardDataResponse(
			payload.Tenant,
			payload.Staff,
			payload.Population,
			payload.Finance,
			new TenantDashboardPendingActionsResponse(
				payload.PendingActions.ReportsWaitingApproval,
				payload.PendingActions.PayrollsWaitingApproval,
				payload.PendingActions.InvoicesWaitingApproval,
				payload.PendingActions.OpenComplaints,
				unreadNotifications),
			payload.Services);

		var staleAfter =
			TimeSpan.FromMinutes(options.StaleAfterMinutes);

		var status =
			now - snapshot.DataThrough > staleAfter
				? "stale"
				: "ready";

		var generatedAt =
			snapshot.UpdatedAt ?? snapshot.CreatedAt;

		return GetTenantOperationsDashboardResult.Success(
			new TenantOperationsDashboardResponse(
				tenantId,
				status,
				generatedAt,
				snapshot.DataThrough,
				snapshot.DataThrough.AddMinutes(
					options.RefreshIntervalMinutes),
				"UTC+07:00",
				new TenantDashboardPeriodResponse(
					snapshot.PeriodYear,
					snapshot.PeriodQuarter,
					snapshot.PeriodFrom,
					snapshot.PeriodTo),
				data));
	}
}