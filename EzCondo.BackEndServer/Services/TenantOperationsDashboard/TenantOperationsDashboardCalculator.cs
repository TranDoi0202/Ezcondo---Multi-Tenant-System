using EzCondo.BackEndServer.Contracts.TenantOperationsDashboard;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Services.ManagementReports;
using Microsoft.EntityFrameworkCore;

namespace EzCondo.BackEndServer.Services.TenantOperationsDashboard;

public sealed class TenantOperationsDashboardCalculator(
	ApplicationDbContext dbContext)
	: ITenantOperationsDashboardCalculator
{
	public async Task<TenantOperationsDashboardSnapshotPayload> CalculateAsync(
		Guid tenantId,
		TenantDashboardPeriod period,
		DateTimeOffset dataThrough,
		CancellationToken cancellationToken = default)
	{
		var tenant = await dbContext.Tenants
			.AsNoTracking()
			.SingleOrDefaultAsync(
				x => x.Id == tenantId,
				cancellationToken);

		if (tenant is null)
		{
			throw new InvalidOperationException(
				$"Không tìm thấy tenant {tenantId}.");
		}

		var periodFromUtc = ToBusinessStartUtc(period.From);
		var periodToExclusiveUtc =
			ToBusinessStartUtc(period.To.AddDays(1));

		var approvedReport = await dbContext.TenantManagementReports
			.AsNoTracking()
			.Where(x =>
				x.TenantId == tenantId &&
				x.Year == period.Year &&
				x.Quarter == period.Quarter &&
				x.Status == TenantManagementReportStatusEnum.Approved)
			.OrderByDescending(x =>
				x.ApprovedAt ?? x.AsOf)
			.Select(x => new ApprovedReportSnapshot(
				x.NewlyActivatedStaffCount,
				x.ResignedStaffCount ??
					x.ManualResignedStaffCount,
				x.ManualActualResidentCount ??
					x.ActualResidentCount,
				x.IsPopulationDataComplete,
				x.BilledAmount,
				x.CollectedAmount,
				x.OutstandingAmount,
				x.PayrollExpenseAmount,
				x.ManualExpenseAmount,
				x.ProfitAmount,
				x.IsFinanceDataComplete))
			.FirstOrDefaultAsync(cancellationToken);

		var workingUsers = dbContext.Users
			.AsNoTracking()
			.Where(x =>
				x.TenantId == tenantId &&
				!x.IsDeleted &&
				x.Status == UserStatusEnum.Active &&
				x.StaffStatus == StaffStatusEnum.Working);

		var workingCount = await workingUsers
			.CountAsync(cancellationToken);

		var managerCount = await dbContext.UserRoles
			.AsNoTracking()
			.Where(x =>
				x.TenantId == tenantId &&
				x.Scope == RoleScopeEnum.Tenant &&
				x.RevokedAt == null &&
				!x.Role.IsDeleted &&
				x.Role.TenantId == tenantId &&
				x.Role.Code == DbInitializer.ManagerRoleCode &&
				x.User.TenantId == tenantId &&
				!x.User.IsDeleted &&
				x.User.Status == UserStatusEnum.Active &&
				x.User.StaffStatus == StaffStatusEnum.Working)
			.Select(x => x.UserId)
			.Distinct()
			.CountAsync(cancellationToken);

		var staffCount = await dbContext.UserRoles
			.AsNoTracking()
			.Where(x =>
				x.TenantId == tenantId &&
				x.Scope == RoleScopeEnum.Tenant &&
				x.RevokedAt == null &&
				!x.Role.IsDeleted &&
				x.Role.TenantId == tenantId &&
				x.Role.Code == DbInitializer.StaffRoleCode &&
				x.User.TenantId == tenantId &&
				!x.User.IsDeleted &&
				x.User.Status == UserStatusEnum.Active &&
				x.User.StaffStatus == StaffStatusEnum.Working)
			.Select(x => x.UserId)
			.Distinct()
			.CountAsync(cancellationToken);

		var newStaffCount = await workingUsers
			.Where(x =>
				x.CreatedAt >= periodFromUtc &&
				x.CreatedAt < periodToExclusiveUtc)
			.CountAsync(cancellationToken);

		var resignedStaffCount = await dbContext.Users
			.AsNoTracking()
			.Where(x =>
				x.TenantId == tenantId &&
				!x.IsDeleted &&
				x.StaffStatus == StaffStatusEnum.Resigned &&
				x.UpdatedAt.HasValue &&
				x.UpdatedAt.Value >= periodFromUtc &&
				x.UpdatedAt.Value < periodToExclusiveUtc)
			.CountAsync(cancellationToken);

		var residentAccountCount = await dbContext.UserRoles
			.AsNoTracking()
			.Where(x =>
				x.TenantId == tenantId &&
				x.Scope == RoleScopeEnum.Tenant &&
				x.RevokedAt == null &&
				!x.Role.IsDeleted &&
				x.Role.TenantId == tenantId &&
				x.Role.Code == DbInitializer.ResidentRoleCode &&
				x.User.TenantId == tenantId &&
				!x.User.IsDeleted &&
				x.User.Status == UserStatusEnum.Active)
			.Select(x => x.UserId)
			.Distinct()
			.CountAsync(cancellationToken);

		var activeContractCount = await dbContext.Contracts
			.AsNoTracking()
			.CountAsync(x =>
				x.TenantId == tenantId &&
				!x.IsDeleted &&
				x.StartsAt <= dataThrough &&
				x.EndsAt > dataThrough,
				cancellationToken);

		var contractedApartmentCount = await dbContext.Apartments
			.AsNoTracking()
			.CountAsync(x =>
				x.TenantId == tenantId &&
				!x.IsDeleted &&
				(
					x.OccupancyStatus ==
						ApartmentOccupancyStatusEnum.Contracted ||
					x.OccupancyStatus ==
						ApartmentOccupancyStatusEnum.ResidentAssigned
				),
				cancellationToken);

		var residentAssignedApartmentCount =
			await dbContext.Apartments
				.AsNoTracking()
				.CountAsync(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.OccupancyStatus ==
						ApartmentOccupancyStatusEnum.ResidentAssigned,
					cancellationToken);

		var reportsWaitingApproval =
			await dbContext.TenantManagementReports
				.AsNoTracking()
				.CountAsync(x =>
					x.TenantId == tenantId &&
					x.Status == TenantManagementReportStatusEnum.Submitted,
					cancellationToken);

		var payrollsWaitingApproval =
			await dbContext.Payrolls
				.AsNoTracking()
				.CountAsync(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == PayrollStatusEnum.Pending_approval,
					cancellationToken);

		var invoicesWaitingApproval =
			await dbContext.Invoices
				.AsNoTracking()
				.CountAsync(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == TenantInvoiceStatus.Pending_approval,
					cancellationToken);

		var openComplaints =
			await dbContext.Complaints
				.AsNoTracking()
				.CountAsync(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status != ComplaintStatusEnum.Resolved &&
					x.Status != ComplaintStatusEnum.Rejected,
					cancellationToken);

		var activeServiceCount =
			await dbContext.Services
				.AsNoTracking()
				.CountAsync(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == ServiceStatusEnum.Active,
					cancellationToken);

		return new TenantOperationsDashboardSnapshotPayload(
			new TenantDashboardTenantResponse(
				tenant.Code,
				tenant.Slug,
				tenant.LegalName,
				tenant.Status.ToString()),

			new TenantDashboardStaffResponse(
				workingCount,
				managerCount,
				staffCount,
				approvedReport?.NewStaffCount ?? newStaffCount,
				approvedReport?.ResignedStaffCount ??
					resignedStaffCount),

			new TenantDashboardPopulationResponse(
				residentAccountCount,
				activeContractCount,
				contractedApartmentCount,
				residentAssignedApartmentCount,
				approvedReport?.ActualResidentCount,
				approvedReport?.IsPopulationComplete ?? false),

			new TenantDashboardFinanceResponse(
				approvedReport?.BilledAmount,
				approvedReport?.CollectedAmount,
				approvedReport?.OutstandingAmount,
				approvedReport?.PayrollExpenseAmount,
				approvedReport?.ManualExpenseAmount,
				approvedReport?.ProfitAmount,
				approvedReport?.IsFinanceComplete ?? false),

			new TenantDashboardPendingActionsSnapshotResponse(
				reportsWaitingApproval,
				payrollsWaitingApproval,
				invoicesWaitingApproval,
				openComplaints),

			new TenantDashboardServicesResponse(
				activeServiceCount));
	}

	private static DateTimeOffset ToBusinessStartUtc(
		DateOnly date)
	{
		var localDateTime = date.ToDateTime(
			TimeOnly.MinValue);

		var localDate = new DateTimeOffset(
			localDateTime,
			TimeSpan.FromHours(7));

		return localDate.ToUniversalTime();
	}

	private sealed record ApprovedReportSnapshot(
		int? NewStaffCount,
		int? ResignedStaffCount,
		int? ActualResidentCount,
		bool IsPopulationComplete,
		decimal? BilledAmount,
		decimal? CollectedAmount,
		decimal? OutstandingAmount,
		decimal? PayrollExpenseAmount,
		decimal? ManualExpenseAmount,
		decimal? ProfitAmount,
		bool IsFinanceComplete);
}