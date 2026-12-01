using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Apartments
{
	public sealed class SearchApartmentsRequest
	{
		[StringLength(
			100,
			ErrorMessage ="Từ khóa không được vượt quá 100 ký tự.")]
		public string? Query { get; set; }
		[Range(1, int.MaxValue)]
		public int PageNumber { get; set; } = 1;
		[Range(1, 100)]
		public int PageSize { get; set; } = 20;
	}
}
