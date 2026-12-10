namespace EzCondo.BackEndServer.Contracts.Attendance;

public sealed record AttendanceQrSessionResponse(
	Guid QrSessionId,
	string Payload,
	DateOnly BusinessDate,
	DateTimeOffset IssuedAt,
	DateTimeOffset ExpiresAt,
	int TtlSeconds);
