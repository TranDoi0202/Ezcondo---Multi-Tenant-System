using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Contracts.Payrolls;

public sealed record PayrollListItemResponse
(
	Guid PayrollId,
	string Title,
	DateOnly PayrollMonth,
	DateOnly PaymentDate,
	PayrollStatusEnum Status,
	int Version,
	int DetailCount,
	decimal TotalNetpay,
	DateTimeOffset CreatedAt,
	DateTimeOffset? SubmittedAt,
	DateTimeOffset? ApprovedAt,
	DateTimeOffset? PublishedAt);