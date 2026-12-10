namespace EzCondo.BackEndServer.Contracts.Payrolls;

public sealed record GetOwnPayrollListRequest(
	int PageNumber = 1,
	int PageSize = 20,
	int? Year = null);
