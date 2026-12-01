namespace EzCondo.BackEndServer.Contracts.ManagementReports
{
	public sealed record UpdateTenantManagementReportRequest
	(
		int? ManualResignedStaffCount,
		int? ManualActualResidentCount,
		string? ManagerNote,
		IReadOnlyList<ManualReportExpenseRequest> Expenses);
}
