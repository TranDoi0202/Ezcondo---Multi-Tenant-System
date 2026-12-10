using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Apartments;

public sealed class CreateApartmentRequest
{
	[Required]
	[StringLength(50, MinimumLength = 1)]
	public string ApartmentNo { get; set; } = string.Empty;

	[Range(typeof(decimal), "0.01", "99999999.99")]
	public decimal AreaM2 { get; set; }

	[Range(0, 100)]
	public int Bedroom { get; set; }

	[StringLength(50)]
	public string? BuildingBlock { get; set; }

	[Range(0, 200)]
	public int? Floor { get; set; }

	[StringLength(1000)]
	public string? InternalNote { get; set; }
}
