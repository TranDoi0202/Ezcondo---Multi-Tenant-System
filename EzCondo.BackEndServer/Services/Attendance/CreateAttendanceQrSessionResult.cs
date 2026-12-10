using EzCondo.BackEndServer.Contracts.Attendance;

namespace EzCondo.BackEndServer.Services.Attendance;

public sealed record CreateAttendanceQrSessionResult(
	AttendanceQrSessionResponse? Value,
	CreateAttendanceQrSessionFailure Failure)
{
	public bool IsSuccess =>
		Failure == CreateAttendanceQrSessionFailure.None &&
		Value is not null;

	public static CreateAttendanceQrSessionResult Success(
		AttendanceQrSessionResponse value)
	{
		ArgumentNullException.ThrowIfNull(value);
		return new(value, CreateAttendanceQrSessionFailure.None);
	}

	public static CreateAttendanceQrSessionResult Failed(
		CreateAttendanceQrSessionFailure failure)
	{
		if (failure == CreateAttendanceQrSessionFailure.None)
		{
			throw new ArgumentException(
				"Failure không được là None.", nameof(failure));
		}

		return new(null, failure);
	}
}
