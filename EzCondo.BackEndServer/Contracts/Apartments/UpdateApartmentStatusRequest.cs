using EzCondo.BackEndServer.Data.Enums;
using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Apartments
{
	public sealed class UpdateApartmentStatusRequest
	{
		[Required]
		public ApartmentOccupancyStatusEnum Status { get; set; }

		public DateTimeOffset? ExpectedUpdatedAt { get; set; }

		[Required]
		[StringLength(500, MinimumLength = 5)]
		public string Reason { get; set; } = string.Empty;
	}
}
