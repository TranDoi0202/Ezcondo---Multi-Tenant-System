namespace EzCondo.BackEndServer.Infrastructure.Notifications;

public static class NotificationTypes
{
	public const string ComplaintStatusChanged =
		"complaint.status_changed";

	public const string InvitationCreated =
		"invitation.created";

	public const string InvoiceIssued =
		"invoice.issued";

	public const string SubscriptionExpiring =
		"subscription.expiring";

	public const string SubscriptionExpiryFinalNotice =
		"subscription.expiry_final_notice";

	public const string SubscriptionExpired =
		"subscription.expired";

	public const string ManagementReportApproved =
		"management_report.approved";

	public const string PayrollSubmittedForApproval =
		"payroll.submitted_for_approval";

	public const string PayrollApproved =
		"payroll.approved";

	public const string PayrollDraftPublished =
		"payroll.draft_published";

	public const string PayrollEmployeeConfirmed =
		"payroll.employee_confirmed";

	public const string ManagementReportSubmitted =
	"management_report.submitted";
}
