namespace EzCondo.BackEndServer.Infrastructure.Authentication
{
	public static class AuthPolicies
	{
		public const string PlatformScope = "Scope:platform";
		public const string TenantScope = "Scope:tenant";
		public const string PlatformTenantInvitationPermission =
			"platform.tenant_invitations.create";

		public const string PlatformTenantInvitationCreate =
			"Permission:platform.tenant_invitations.create";

		public const string TenantManagerInvitationCreate =
			"Permission:tenant.managers.invite";

		public const string TenantServiceRead =
			"Permission:tenant.services.read";

		public const string TenantManagementReportSubmit =
			"Permission:tenant.reports.submit";

		public const string TenantManagementReportUpdate =
			"Permission:tenant.reports.update";

		public const string TenantManagementReportCreate =
			"Permission:tenant.reports.create";

		public const string TenantPayrollIssue =
			"Permission:tenant.payroll_batches.issue";

		public const string TenantServiceUpdate =
			"Permission:tenant.services.update";

		public const string TenantServiceCreate =
			"Permission:tenant.services.create";

		public const string TenantPayrollSubmit =
			"Permission:tenant.payroll_batches.submit";

		public const string TenantStaffInvitationCreate =
			"Permission:tenant.staff.invite";

		public const string TenantPayrollUpdate =
			"Permission:tenant.payroll_batches.update";

		public const string TenantStaffDetailRead =
			"Permission:tenant.staff.detail.read";

		public const string TenantPayrollCreate =
			"Permission:tenant.payroll_batches.create";

		public const string TenantStaffUpdate =
			"Permission:tenant.staff.update";

		public const string TenantInvoiceCreate =
			"Permission:tenant.invoices.create";

		public const string TenantInvoiceUpdate =
			"Permission:tenant.invoices.update";
		public const string TenantInvoiceIssue =
			"Permission:tenant.invoices.issue";

		public const string TenantApartmentRead =
			"Permission:tenant.apartments.read";

		public const string TenantApartmentUpdate =
			"Permission:tenant.apartments.update";

		public const string TenantContractImport =
			"Permission:tenant.contracts.import";
		
		public const string TenantApartmentStatusUpdate=
			"Permission:tenant.apartments.update_status";

		public const string TenantContractRead =
			"Permission:tenant.contracts.read";

		public const string TenantResidentCreateAndInvite =
			"Permission:tenant.residents.create_and_invite";

		public const string TenantResidentRead =
			"Permission:tenant.residents.read";

		public const string TenantComplaintRead =
			"Permission:tenant.complaints.read";

		public const string TenantNotificationRead =
			"Permission:tenant.notifications.read";

		public const string TenantComplaintUpdate =
			"Permission:tenant.complaints.update";

		public const string TenantComplaintResolve =
			"Permission:tenant.complaints.resolve";

		public const string TenantStaffRead =
			"Permission:tenant.staff.read";
	}
}
