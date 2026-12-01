using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Apartments
{
	public sealed class UpdateApartmentRequest : IValidatableObject
	{
		[MaxLength(50)]
		public string? BuildingBlock { get; set; }
		public bool ClearBuildingBlock { get; set; }
		[Range(0, 200)]
		public int? Floor { get; set; }
		public bool ClearFloor { get; set; }
		[MaxLength(1000)]
		public string? InternalNote { get; set; }
		public bool ClearInternalNote { get; set; }
		public DateTimeOffset? ExpectedUpdatedAt { get; set; }
		[Required]
		[StringLength(500, MinimumLength = 5)]
		public string Reason { get; set; } = string.Empty;

		public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
		{
			if(BuildingBlock is not null && ClearBuildingBlock)
			{
				yield return new ValidationResult(
					"Không thể vừa cập nhật vừa xóa block.",
					new[]
					{
						nameof(BuildingBlock),
						nameof(ClearBuildingBlock)
					});
			}

			if(Floor.HasValue && ClearFloor)
			{
				yield return new ValidationResult(
					"Không thể vừa cập nhật vừa xóa tầng.",
					new[]
					{
						nameof(Floor),
						nameof(ClearFloor)
					});
			}

			if(InternalNote is not null && ClearInternalNote)
			{
				yield return new ValidationResult(
					"Không thể vừa cập nhật vừa xóa ghi chú.",
					new[]
					{
						nameof(InternalNote),
						nameof(ClearInternalNote)
					});
			}
		}
	}
}
