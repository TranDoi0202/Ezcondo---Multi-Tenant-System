namespace EzCondo.BackEndServer.Contracts.Attendance;

public sealed record CheckInAttendanceResponse(
	Guid AttendanceId,
	Guid StaffId,
	DateOnly BusinessDate,
	DateTimeOffset CheckInAt,
	string Status,
	string Source,
	string Message);
