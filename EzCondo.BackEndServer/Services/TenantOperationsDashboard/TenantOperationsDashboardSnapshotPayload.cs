using EzCondo.BackEndServer.Contracts.TenantOperationsDashboard;

public sealed record TenantOperationsDashboardSnapshotPayload(
	TenantDashboardTenantResponse Tenant,
	TenantDashboardStaffResponse Staff,
	TenantDashboardPopulationResponse Population,
	TenantDashboardFinanceResponse Finance,
	TenantDashboardPendingActionsSnapshotResponse PendingActions,
	TenantDashboardServicesResponse Services);

public sealed record TenantDashboardPendingActionsSnapshotResponse(
	int ReportsWaitingApproval,
	int PayrollsWaitingApproval,
	int InvoicesWaitingApproval,
	int OpenComplaints);