namespace EzCondo.BackEndServer.Contracts.Payrolls;

public sealed record PayrollDetailConfirmedResponse(
	Guid PayrollId,
	Guid PayrollDetailId,
	string Status,
	int PayrollVersion,
	DateTimeOffset ConfirmedAt);
