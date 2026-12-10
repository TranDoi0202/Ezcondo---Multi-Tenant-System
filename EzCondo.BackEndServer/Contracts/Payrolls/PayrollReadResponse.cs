using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Payrolls;

public sealed record PayrollReadResponse
(
	Guid PayrollId,
	Guid TenantId,
	string Title,
	DateOnly PayrollMonth,
	DateOnly PeriodFrom,
	DateOnly PeriodTo,
	DateOnly PaymentDate,
	PayrollStatusEnum Status,
	int Version,
	decimal TotalBaseSalary,
	decimal TotalAllowance,
	decimal TotalBonus,
	decimal TotalDeduction,
	decimal TotalPenalty,
	decimal TotalAdditionalWorkingDayAmount,
	decimal Netpay,
	Guid CreatedBy,
	DateTimeOffset CreatedAt,
	Guid? SubmittedByManagerId,
	DateTimeOffset? SubmittedAt,
	Guid? ApprovedByOwnerId,
	DateTimeOffset? ApprovedAt,
	DateTimeOffset? PublishedAt,
	IReadOnlyList<PayrollDetailReadResponse> Details);