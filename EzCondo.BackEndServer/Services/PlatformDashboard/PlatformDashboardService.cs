using System.Data;
using System.Text.Json;
using EzCondo.BackEndServer.Contracts.PlatformDashboard;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.PlatformDashboard;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EzCondo.BackEndServer.Services.PlatformDashboard;

public sealed class PlatformDashboardService(
	ApplicationDbContext dbContext,
	TimeProvider timeProvider,
	IOptions<PlatformDashboardOptions> optionsAccessor)
	: IPlatformDashboardService
{
	private const string SnapshotKey = "platform_home";
	private const long SnapshotAdvisoryLockKey = 7_398_260_110_100_002;
	private const string TimeZone = "UTC+07:00";
	private readonly PlatformDashboardOptions options = optionsAccessor.Value;

	public async Task<GetPlatformDashboardResult> GetAsync(
		CancellationToken cancellationToken = default)
	{
		var now = timeProvider.GetUtcNow();
		var snapshot = await dbContext.PlatformDashboardSnapshots
			.AsNoTracking()
			.SingleOrDefaultAsync(
				x => x.SnapshotKey == SnapshotKey,
				cancellationToken);

		if (snapshot is null)
		{
			return GetPlatformDashboardResult.Success(
				CreateEmptyResponse(now));
		}

		PlatformDashboardDataResponse? data;
		try
		{
			data = JsonSerializer.Deserialize<PlatformDashboardDataResponse>(
				snapshot.PayloadJson);
		}
		catch (JsonException)
		{
			return GetPlatformDashboardResult.Failed(
				GetPlatformDashboardFailure.SnapshotInvalid);
		}

		if (data is null)
		{
			return GetPlatformDashboardResult.Failed(
				GetPlatformDashboardFailure.SnapshotInvalid);
		}

		var staleAfter = TimeSpan.FromMinutes(options.StaleAfterMinutes);
		var status = now - snapshot.DataThrough > staleAfter
			? "stale"
			: "ready";

		return GetPlatformDashboardResult.Success(
			CreateResponse(
				status,
				snapshot.DataThrough,
				snapshot.WindowStart,
				snapshot.WindowEnd,
				data));
	}

	public async Task<GetPlatformDashboardResult> RefreshAsync(
		CancellationToken cancellationToken = default)
	{
		var dataThrough = timeProvider.GetUtcNow();
		var windowStart = dataThrough.AddHours(-24);
		var windowEnd = dataThrough;

		await using var transaction =
			await dbContext.Database.BeginTransactionAsync(
				IsolationLevel.RepeatableRead,
				cancellationToken);

		if (dbContext.Database.IsNpgsql())
		{
			await dbContext.Database.ExecuteSqlRawAsync(
				$"SELECT pg_advisory_xact_lock({SnapshotAdvisoryLockKey});",
				cancellationToken);
		}

		var data = new PlatformDashboardDataResponse(
			await BuildTenantStatisticsAsync(dataThrough, cancellationToken),
			await BuildRevenueStatisticsAsync(
				windowStart, windowEnd, cancellationToken),
			await BuildRenewalStatisticsAsync(
				windowStart, windowEnd, cancellationToken),
			await BuildUserStatisticsAsync(cancellationToken));

		var snapshot = await dbContext.PlatformDashboardSnapshots
			.SingleOrDefaultAsync(
				x => x.SnapshotKey == SnapshotKey,
				cancellationToken);

		if (snapshot is null)
		{
			snapshot = new PlatformDashboardSnapshot
			{
				SnapshotKey = SnapshotKey
			};
			dbContext.PlatformDashboardSnapshots.Add(snapshot);
		}

		snapshot.WindowStart = windowStart;
		snapshot.WindowEnd = windowEnd;
		snapshot.DataThrough = dataThrough;
		snapshot.PayloadJson = JsonSerializer.Serialize(data);

		await dbContext.SaveChangesAsync(cancellationToken);
		await transaction.CommitAsync(cancellationToken);

		return GetPlatformDashboardResult.Success(
			CreateResponse(
				"ready",
				dataThrough,
				windowStart,
				windowEnd,
				data));
	}

	private async Task<TenantStatisticsResponse> BuildTenantStatisticsAsync(
		DateTimeOffset now,
		CancellationToken cancellationToken)
	{
		var totalTenants = await dbContext.Tenants
			.AsNoTracking()
			.CountAsync(cancellationToken);

		var operationalTenants = await dbContext.Tenants
			.AsNoTracking()
			.CountAsync(
				x => x.Status == TenantStatusEnum.Active ||
					(x.Status == TenantStatusEnum.Trial && x.TrialEndsAt > now),
				cancellationToken);

		var statusRows = await dbContext.Tenants
			.AsNoTracking()
			.GroupBy(x => x.Status)
			.Select(group => new { Status = group.Key, Count = group.Count() })
			.ToListAsync(cancellationToken);

		var byStatus = Enum.GetValues<TenantStatusEnum>()
			.Select(status => new TenantStatusCountResponse(
				status,
				statusRows.FirstOrDefault(x => x.Status == status)?.Count ?? 0))
			.ToList();

		return new TenantStatisticsResponse(
			totalTenants, operationalTenants, byStatus);
	}

	private async Task<RevenueStatisticsResponse> BuildRevenueStatisticsAsync(
		DateTimeOffset windowStart,
		DateTimeOffset windowEnd,
		CancellationToken cancellationToken)
	{
		var rows = await dbContext.SubscriptionPaymentAllocations
			.AsNoTracking()
			.Where(x =>
				x.PaymentTransaction.Status == PaymentTransactionStatus.Verified &&
				x.PaymentTransaction.OccurredAt >= windowStart &&
				x.PaymentTransaction.OccurredAt < windowEnd)
			.Select(x => new
			{
				TransactionId = x.PaymentTransaction.Id,
				Amount = x.AmountApplied,
				Currency = x.PaymentTransaction.Currency,
				PlanId = x.SubscriptionPaymentAttempt.SubscriptionInvoice
					.Subscription.PlanId,
				PlanName = x.SubscriptionPaymentAttempt.SubscriptionInvoice
					.Subscription.Plan.Name
			})
			.ToListAsync(cancellationToken);

		var totalPaid = rows
			.GroupBy(x => x.Currency.Trim())
			.Select(group => new MoneyResponse(
				group.Key, group.Sum(x => x.Amount)))
			.OrderBy(x => x.Currency)
			.ToList();

		var byPlan = rows
			.GroupBy(x => new
			{
				x.PlanId,
				x.PlanName,
				Currency = x.Currency.Trim()
			})
			.Select(group => new RevenueByPlanResponse(
				group.Key.PlanId,
				group.Key.PlanName,
				group.Key.Currency,
				group.Sum(x => x.Amount)))
			.OrderBy(x => x.PlanName)
			.ThenBy(x => x.Currency)
			.ToList();

		var verifiedTransactionCount = rows
			.Select(x => x.TransactionId)
			.Distinct()
			.Count();

		return new RevenueStatisticsResponse(
			totalPaid, byPlan, verifiedTransactionCount);
	}

	private async Task<RenewalStatisticsResponse> BuildRenewalStatisticsAsync(
		DateTimeOffset windowStart,
		DateTimeOffset windowEnd,
		CancellationToken cancellationToken)
	{
		var rows = await dbContext.SubscriptionRenewalRequests
			.AsNoTracking()
			.Where(x => x.CreatedAt >= windowStart && x.CreatedAt < windowEnd)
			.Select(x => new
			{
				PlanId = x.SelectedPlanId ?? x.Subscription.PlanId,
				PlanName = x.PlanNameSnapshot ?? x.Subscription.Plan.Name,
				x.Status
			})
			.ToListAsync(cancellationToken);

		var byPlan = rows
			.GroupBy(x => new { x.PlanId, x.PlanName })
			.Select(group =>
			{
				var renewed = group.Count(x =>
					x.Status == SubscriptionRenewalRequestStatus.Activated);
				var declined = group.Count(x =>
					x.Status == SubscriptionRenewalRequestStatus.TenantDeclined);
				var expired = group.Count(x =>
					x.Status == SubscriptionRenewalRequestStatus.Expired);
				var pending = group.Count(x =>
					x.Status != SubscriptionRenewalRequestStatus.Activated &&
					x.Status != SubscriptionRenewalRequestStatus.TenantDeclined &&
					x.Status != SubscriptionRenewalRequestStatus.Expired);
				var completed = renewed + declined + expired;
				decimal? rate = completed == 0
					? null
					: Math.Round(renewed * 100m / completed, 2);

				return new RenewalByPlanResponse(
					group.Key.PlanId,
					group.Key.PlanName,
					group.Count(),
					renewed,
					declined,
					pending,
					expired,
					rate);
			})
			.OrderBy(x => x.PlanName)
			.ToList();

		var eligible = byPlan.Sum(x => x.EligibleCount);
		var renewedTotal = byPlan.Sum(x => x.RenewedCount);
		var declinedTotal = byPlan.Sum(x => x.DeclinedCount);
		var pendingTotal = byPlan.Sum(x => x.PendingCount);
		var expiredTotal = byPlan.Sum(x => x.ExpiredCount);
		var completedTotal = renewedTotal + declinedTotal + expiredTotal;
		decimal? totalRate = completedTotal == 0
			? null
			: Math.Round(renewedTotal * 100m / completedTotal, 2);

		return new RenewalStatisticsResponse(
			eligible,
			renewedTotal,
			declinedTotal,
			pendingTotal,
			expiredTotal,
			totalRate,
			byPlan);
	}

	private async Task<ActiveUserStatisticsResponse> BuildUserStatisticsAsync(
		CancellationToken cancellationToken)
	{
		var activeUsersQuery = dbContext.Users
			.AsNoTracking()
			.Where(x => !x.IsDeleted && x.Status == UserStatusEnum.Active);

		var activeUsers = await activeUsersQuery.CountAsync(cancellationToken);
		var activePlatformUsers = await activeUsersQuery.CountAsync(
			x => x.TenantId == null, cancellationToken);
		var activeTenantUsers = await activeUsersQuery.CountAsync(
			x => x.TenantId != null, cancellationToken);

		return new ActiveUserStatisticsResponse(
			activeUsers, activePlatformUsers, activeTenantUsers);
	}

	private PlatformDashboardResponse CreateEmptyResponse(DateTimeOffset now) =>
		new(
			"initializing",
			null,
			null,
			null,
			null,
			now.AddMinutes(options.RefreshIntervalMinutes),
			"UTC+07:00",
			null);

	private PlatformDashboardResponse CreateResponse(
		string status,
		DateTimeOffset dataThrough,
		DateTimeOffset windowStart,
		DateTimeOffset windowEnd,
		PlatformDashboardDataResponse data) =>
		new(
			status,
			dataThrough,
			dataThrough,
			windowStart,
			windowEnd,
			dataThrough.AddMinutes(options.RefreshIntervalMinutes),
			"UTC+07:00",
			data);
}
