namespace EzCondo.BackEndServer.Contracts.ManagementReports
{
	public sealed record TenantManagementReportResponse
	(
		Guid Id,
		Guid TenantId,
		int Year,
		int Quarter,
		DateOnly PeriodFrom,
		DateOnly PeriodTo,
		DateTimeOffset AsOf,
		string Status,
		StaffReportSection Staff,
		FinancialReportSection Financial,
		PopulationReportSection Population,
		string? MissingDataNote,
		IReadOnlyList<ManualReportExpenseResponse> Expenses,
		DateTimeOffset CreatedAt,
		DateTimeOffset? UpdatedAt,
		DateTimeOffset? SubmittedAt);

	public sealed record StaffReportSection(
		int WorkingStaffCount,
		int ManagerCount,
		int StaffCount,
		int NewlyActivatedStaffCount,
		int? ResignedStaffCount,
		int UnknownEmploymentDateCount);

	public sealed record FinancialReportSection(
		decimal? BilledAmount,
		decimal? CollectedAmount,
		decimal? OutstandingAmount,
		decimal? PayrollExpenseAmount,
		decimal? ManualExpenseAmount,
		decimal? ProfitAmount,
		bool IsComplete);

	public sealed record PopulationReportSection(
		int ActiveResidentAccountCount,
		int ActiveResidentContractCount,
		int OccupiedApartmentCount,
		int? ActualResidentCount,
		int NewResidentAccountCount,
		int NewContractCount,
		int EndedContractCount,
		int PopulationHistoryChangeCount,
		bool IsComplete);

	public sealed record ManualReportExpenseResponse(
		Guid Id,
		string Category,
		decimal Amount,
		DateOnly OccurredOn,
		string? Description);
}
