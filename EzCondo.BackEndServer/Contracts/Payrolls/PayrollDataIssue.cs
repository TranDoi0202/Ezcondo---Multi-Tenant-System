namespace EzCondo.BackEndServer.Contracts.Payrolls
{
	public sealed record PayrollDataIssue
	(
		Guid StaffId,
		string StaffName,
		string Code,
		string Message
	);
}
