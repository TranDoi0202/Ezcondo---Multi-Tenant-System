using EzCondo.BackEndServer.Contracts.Attendance;

namespace EzCondo.BackEndServer.Services.Attendance;

public sealed record CheckInAttendanceResult(
	CheckInAttendanceResponse? Value,
	CheckInAttendanceFailure Failure)
{
	public bool IsSuccess =>
		Failure == CheckInAttendanceFailure.None &&
		Value is not null;

	public static CheckInAttendanceResult Success(
		CheckInAttendanceResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);
		return new(value, CheckInAttendanceFailure.None);
	}

	public static CheckInAttendanceResult Failed(
		CheckInAttendanceFailure failure)
	{
		if (failure == CheckInAttendanceFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.", nameof(failure));
		}

		return new(null, failure);
	}
}
