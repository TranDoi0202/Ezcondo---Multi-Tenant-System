using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Attendance;

public sealed class CheckInAttendanceRequest
{
	[Required]
	[StringLength(256, MinimumLength = 20)]
	public string QrPayload { get; set; } = string.Empty;

	[Required]
	public Guid ClientRequestId { get; set; }
}
