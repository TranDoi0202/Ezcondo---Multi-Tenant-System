namespace EzCondo.BackEndServer.Contracts.Payrolls;

public sealed record PayrollListResponse
(
	int PageNumber,
	int PageSize,
	int TotalCount,
	int TotalPages,
	IReadOnlyList<PayrollListItemResponse> Items);