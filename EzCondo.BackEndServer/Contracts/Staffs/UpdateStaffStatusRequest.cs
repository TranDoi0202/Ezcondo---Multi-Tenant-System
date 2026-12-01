using EzCondo.BackEndServer.Data.Enums;
using System.ComponentModel.DataAnnotations;

namespace EzCondo.BackEndServer.Contracts.Staffs
{
	public sealed class UpdateStaffStatusRequest
	{
		[Required]
		[EnumDataType(typeof(StaffStatusEnum))]
		public StaffStatusEnum? StaffStatus { get; set; }
	}
}
