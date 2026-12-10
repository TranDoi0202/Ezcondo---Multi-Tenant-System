namespace EzCondo.BackEndServer.Contracts.Payrolls;

public sealed record OwnPayrollListResponse(
	int PageNumber,
	int PageSize,
	int TotalCount,
	int TotalPages,
	IReadOnlyList<OwnPayrollListItemResponse> Items);
