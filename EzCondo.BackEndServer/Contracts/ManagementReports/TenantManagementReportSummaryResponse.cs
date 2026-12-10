namespace EzCondo.BackEndServer.Contracts.ManagementReports
{
	public sealed record TenantManagementReportSummaryResponse
	(
		Guid Id,
		int Year,
		int Quarter,
		DateOnly PeriodFrom,
		DateOnly PeriodTo,
		string Status,
		DateTimeOffset AsOf,
		DateTimeOffset? SubmittedAt,
		decimal? CollectedAmount,
		decimal? ProfitAmount,
		int WorkingStaffCount,
		int ActiveResidentAccountCount,
		bool IsPartial,
		string? MissingDataNote);
}
