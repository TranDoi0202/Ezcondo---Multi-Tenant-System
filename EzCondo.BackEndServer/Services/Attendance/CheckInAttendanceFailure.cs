namespace EzCondo.BackEndServer.Services.Attendance;

public enum CheckInAttendanceFailure
{
	None = 0,
	InvalidRequest,
	InvalidIdentity,
	CheckInForbidden,
	StaffNotWorking,
	TenantNotOperational,
	QrNotFound,
	QrExpired,
	AlreadyCheckedIn,
	PersistenceFailure
}
