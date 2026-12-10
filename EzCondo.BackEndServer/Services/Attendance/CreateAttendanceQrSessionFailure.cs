namespace EzCondo.BackEndServer.Services.Attendance;

public enum CreateAttendanceQrSessionFailure
{
	None = 0,
	InvalidIdentity,
	QrGenerationForbidden,
	TenantNotOperational,
	PersistenceFailure
}
