using EzCondo.BackEndServer.Contracts.TenantInformation;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace EzCondo.BackEndServer.Services.TenantInformation;

public sealed class TenantInformationService(
	ApplicationDbContext dbContext,
	ICurrentIdentityContext currentIdentityContext,
	ILogger<TenantInformationService> logger)
	: ITenantInformationService
{
	public async Task<TenantInformationResult> GetAsync(
		CancellationToken cancellationToken = default)
	{
		CurrentIdentity identity;

		try
		{
			identity = currentIdentityContext.GetRequired();
		}
		catch (UnauthorizedAccessException ex)
		{
			logger.LogWarning(
				ex,
				"Không xác định được danh tính khi đọc thông tin chung cư.");

			return TenantInformationResult.Failed(
				TenantInformationFailure.InvalidIdentity);
		}


		if (identity.UserId == Guid.Empty ||
			identity.Scope != RoleScopeEnum.Tenant ||
			identity.TenantId is not Guid tenantId)
		{
			return TenantInformationResult.Failed(
				TenantInformationFailure.InvalidIdentity);
		}

		try
		{
			var activeUser = await dbContext.Users
				.AsNoTracking()
				.AnyAsync(
					x =>
						x.Id == identity.UserId &&
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.Status == UserStatusEnum.Active,
					cancellationToken);

			if (!activeUser)
			{
				return TenantInformationResult.Failed(
					TenantInformationFailure.UserNotFound);
			}

			var isTenantAdmin = await dbContext.UserRoles
				.AsNoTracking()
				.AnyAsync(
					x =>
						x.UserId == identity.UserId &&
						x.TenantId == tenantId &&
						x.Scope == RoleScopeEnum.Tenant &&
						x.RevokedAt == null &&
						!x.Role.IsDeleted &&
						x.Role.Scope == RoleScopeEnum.Tenant &&
						x.Role.TenantId == tenantId &&
						x.Role.Code ==
							DbInitializer.TenantAdminRoleCode,
					cancellationToken);

			if (!isTenantAdmin)
			{
				return TenantInformationResult.Failed(
					TenantInformationFailure.InvalidTenantRole);
			}

			var tenant = await dbContext.Tenants
				.AsNoTracking()
				.Include(x => x.Subscriptions)
					.ThenInclude(x => x.Plan)
				.SingleOrDefaultAsync(
					x => x.Id == tenantId,
					cancellationToken);

			if (tenant is null)
			{
				return TenantInformationResult.Failed(
					TenantInformationFailure.TenantNotFound);
			}

			if (tenant.Status is not
				(TenantStatusEnum.Trial or TenantStatusEnum.Active))
			{
				return TenantInformationResult.Failed(
					TenantInformationFailure.TenantNotOperational);
			}

			var subscription = tenant.Subscriptions
				.Where(x =>
					x.Status is
						SubscriptionStatusEnum.Trial or
						SubscriptionStatusEnum.Active or
						SubscriptionStatusEnum.PastDue)
				.OrderByDescending(x => x.EndsAt)
				.FirstOrDefault();

			TenantSubscriptionSummaryResponse?
				subscriptionResponse = null;

			if (subscription is not null)
			{
				subscriptionResponse =
					new TenantSubscriptionSummaryResponse(
						subscription.Id,
						subscription.PlanId,
						subscription.Plan.Name,
						subscription.Status,
						subscription.BillingCycleMonthsSnapshot,
						subscription.StartsAt,
						subscription.EndsAt);
			}

			var response = new TenantInformationResponse(
				tenant.Id,
				tenant.Code,
				tenant.Slug,
				tenant.LegalName,
				tenant.TaxCode,
				tenant.Address,
				tenant.Status,
				tenant.TrialEndsAt,
				tenant.CreatedAt,
				tenant.UpdatedAt,
				subscriptionResponse);

			return TenantInformationResult.Success(response);
		}
		catch (DbException ex)
		{
			logger.LogError(
				ex,
				"Lỗi database khi đọc thông tin chung cư. " +
				"TenantId={TenantId}",
				tenantId);

			return TenantInformationResult.Failed(
				TenantInformationFailure.PersistenceFailure);
		}
	}
}