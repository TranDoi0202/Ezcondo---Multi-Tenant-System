using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Services.Complaints
{
	public static class ComplaintStatusTransitionRules
	{
		public static bool IsAllowed(
			ComplaintStatusEnum current,
			ComplaintStatusEnum target)
		{
			return current switch
			{
				ComplaintStatusEnum.Submitted =>
					target is ComplaintStatusEnum.Acknowledged
						or ComplaintStatusEnum.Rejected
						or ComplaintStatusEnum.Resolved,

				ComplaintStatusEnum.Acknowledged =>
					target is ComplaintStatusEnum.Rejected
						or ComplaintStatusEnum.Resolved,

				ComplaintStatusEnum.Rejected => false,
				ComplaintStatusEnum.Resolved => false,

				_ => false
			};
		}

		public static bool IsSupportedTarget(
			ComplaintStatusEnum target)
		{
			return target is
				ComplaintStatusEnum.Acknowledged or
				ComplaintStatusEnum.Rejected or
				ComplaintStatusEnum.Resolved;
		}
	}
}
