using System.Data;
using System.Text.Json;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using Microsoft.EntityFrameworkCore;

namespace EzCondo.BackEndServer.Services.TenantOperationsDashboard;

public sealed class TenantOperationsDashboardRefreshService(
	ApplicationDbContext dbContext,
	ITenantOperationsDashboardCalculator calculator,
	TenantDashboardPeriodResolver periodResolver,
	TimeProvider timeProvider,
	ILogger<TenantOperationsDashboardRefreshService> logger)
	: ITenantOperationsDashboardRefreshService
{
	private const string SnapshotKey = "operations_home";

	public async Task RefreshAllAsync(
		CancellationToken cancellationToken = default)
	{
		var now = timeProvider.GetUtcNow();

		var tenantIds = await dbContext.Tenants
			.AsNoTracking()
			.Where(x =>
				x.Status == TenantStatusEnum.Active ||
				(
					x.Status == TenantStatusEnum.Trial &&
					x.TrialEndsAt.HasValue &&
					x.TrialEndsAt.Value > now
				))
			.Select(x => x.Id)
			.ToListAsync(cancellationToken);

		foreach (var tenantId in tenantIds)
		{
			try
			{
				await RefreshTenantAsync(
					tenantId,
					cancellationToken);
			}
			catch (OperationCanceledException)
				when (cancellationToken.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception exception)
			{
				logger.LogError(
					exception,
					"Không thể refresh Tenant Operations Dashboard " +
					"của tenant {TenantId}.",
					tenantId);
			}
		}
	}

	public async Task RefreshTenantAsync(
		Guid tenantId,
		CancellationToken cancellationToken = default)
	{
		var dataThrough = timeProvider.GetUtcNow();
		var period = periodResolver.GetCurrent();

		await using var transaction =
			await dbContext.Database.BeginTransactionAsync(
				IsolationLevel.RepeatableRead,
				cancellationToken);

		if (dbContext.Database.IsNpgsql())
		{
			var lockName =
				$"tenant_operations_dashboard:{tenantId:D}";

			await dbContext.Database.ExecuteSqlInterpolatedAsync(
				$"SELECT pg_advisory_xact_lock(hashtextextended({lockName}, 0));",
				cancellationToken);
		}

		var payload = await calculator.CalculateAsync(
			tenantId,
			period,
			dataThrough,
			cancellationToken);

		var snapshot = await dbContext
			.TenantOperationsDashboardSnapshots
			.SingleOrDefaultAsync(
				x =>
					x.TenantId == tenantId &&
					x.SnapshotKey == SnapshotKey,
				cancellationToken);

		if (snapshot is null)
		{
			snapshot = new TenantOperationsDashboardSnapshot
			{
				TenantId = tenantId,
				SnapshotKey = SnapshotKey
			};

			dbContext.TenantOperationsDashboardSnapshots
				.Add(snapshot);
		}

		snapshot.PeriodYear = period.Year;
		snapshot.PeriodQuarter = period.Quarter;
		snapshot.PeriodFrom = period.From;
		snapshot.PeriodTo = period.To;
		snapshot.DataThrough = dataThrough;
		snapshot.PayloadJson =
			JsonSerializer.Serialize(payload);

		await dbContext.SaveChangesAsync(
			cancellationToken);

		await transaction.CommitAsync(
			cancellationToken);
	}
}