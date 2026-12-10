using EzCondo.BackEndServer.Contracts.Attendance;

namespace EzCondo.BackEndServer.Services.Attendance;

public interface IAttendanceService
{
	Task<CreateAttendanceQrSessionResult> CreateQrSessionAsync(
		CancellationToken cancellationToken = default);

	Task<CheckInAttendanceResult> CheckInAsync(
		CheckInAttendanceRequest request,
		CancellationToken cancellationToken = default);
}
