using EzCondo.BackEndServer.Contracts.Tenants;
using EzCondo.BackEndServer.Data;
using Microsoft.EntityFrameworkCore;

namespace EzCondo.BackEndServer.Services.Tenants;

public sealed class PlatformTenantListService(
	ApplicationDbContext dbContext,
	TimeProvider timeProvider)
	: IPlatformTenantListService
{
	public async Task<GetPlatformTenantListResult> GetAsync(
		GetPlatformTenantListRequest request,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(request);

		if (request.PageNumber < 1 || request.PageSize is < 1 or > 100)
		{
			return GetPlatformTenantListResult.Failed(
				GetPlatformTenantListFailure.InvalidRequest);
		}

		var tenantsQuery = dbContext.Tenants
			.AsNoTracking()
			.OrderByDescending(x => x.CreatedAt)
			.ThenByDescending(x => x.Id);

		var totalCount = await tenantsQuery.CountAsync(cancellationToken);
		var totalPages = totalCount == 0
			? 0
			: (int)Math.Ceiling(totalCount / (double)request.PageSize);

		if (totalCount == 0 || request.PageNumber > totalPages)
		{
			return GetPlatformTenantListResult.Success(
				new PlatformTenantListResponse(
					request.PageNumber,
					request.PageSize,
					totalCount,
					totalPages,
					Array.Empty<PlatformTenantListItemResponse>()));
		}

		var skip = checked((request.PageNumber - 1) * request.PageSize);
		var tenants = await tenantsQuery
			.Skip(skip)
			.Take(request.PageSize)
			.Select(x => new PlatformTenantListItemResponse(
				x.Id,
				x.LegalName,
				x.TaxCode,
				x.Address,
				x.Code,
				x.Slug,
				x.Status,
				x.TrialEndsAt,
				x.SuspensionEffectiveAt,
				x.SuspendedAt,
				x.CreatedAt,
				x.UpdatedAt,
				null))
			.ToListAsync(cancellationToken);

		var tenantIds = tenants
			.Select(x => x.Id)
			.ToArray();

		var subscriptionRows = await dbContext.Subscriptions
			.AsNoTracking()
			.Where(x => tenantIds.Contains(x.TenantId))
			.Select(x => new
			{
				x.TenantId,
				x.Id,
				x.PlanId,
				PlanName = x.Plan.Name,
				x.Status,
				x.BillingCycleMonthsSnapshot,
				x.StartsAt,
				x.EndsAt
			})
			.ToListAsync(cancellationToken);
		var today = DateOnly.FromDateTime(
			timeProvider.GetUtcNow().UtcDateTime);

		var latestSubscriptionByTenant = subscriptionRows
			.GroupBy(x => x.TenantId)
			.ToDictionary(
				group => group.Key,
				group => group
					.OrderByDescending(x =>
						x.StartsAt <= today && today <= x.EndsAt)
					.ThenByDescending(x => x.StartsAt)
					.ThenByDescending(x => x.Id)
					.First());

		var items = tenants
			.Select(tenant =>
			{
				if (!latestSubscriptionByTenant.TryGetValue(
						tenant.Id,
						out var subscription))
				{
					return tenant;
				}

				return tenant with
				{
					Subscription = new PlatformTenantSubscriptionSummaryResponse(
						subscription.Id,
						subscription.PlanId,
						subscription.PlanName,
						subscription.Status,
						subscription.BillingCycleMonthsSnapshot,
						subscription.StartsAt,
						subscription.EndsAt)
				};
			})
			.ToList();

		return GetPlatformTenantListResult.Success(
			new PlatformTenantListResponse(
				request.PageNumber,
				request.PageSize,
				totalCount,
				totalPages,
				items));
	}
}
