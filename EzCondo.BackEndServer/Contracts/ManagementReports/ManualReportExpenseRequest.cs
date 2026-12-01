namespace EzCondo.BackEndServer.Contracts.ManagementReports
{
	public sealed record ManualReportExpenseRequest
	(
		string Category,
		decimal Amount,
		DateOnly OccurredOn,
		string? Description);
}
