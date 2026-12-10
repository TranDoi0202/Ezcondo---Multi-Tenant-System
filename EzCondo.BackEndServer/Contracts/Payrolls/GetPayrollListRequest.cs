using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Payrolls;

public sealed record GetPayrollListRequest
(
	int PageNumber = 1,
	int PageSize = 20,
	int? Year = null,
	int? Month = null,
	PayrollStatusEnum? Status = null);