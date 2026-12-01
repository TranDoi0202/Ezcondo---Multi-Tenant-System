using EzCondo.BackEndServer.Contracts.Staffs;

namespace EzCondo.BackEndServer.Services.Staff
{
	public sealed record StaffStatusUpdateResult(
		UpdateStaffStatusResponse? Value,
		StaffStatusUpdateFailure Failure)
	{
		public bool IsSuccess =>
			Failure == StaffStatusUpdateFailure.None &&
			Value is not null;

		public static StaffStatusUpdateResult Success(
			UpdateStaffStatusResponse value)
		{
			ArgumentNullException.ThrowIfNull(value);

			return new(
				value,
				StaffStatusUpdateFailure.None);
		}

		public static StaffStatusUpdateResult Failed(
			StaffStatusUpdateFailure failure)
		{
			if(failure == StaffStatusUpdateFailure.None)
			{
				throw new ArgumentException(
					"Failure không được là None.",
					nameof(failure));
			}

			return new(null, failure);
		}
	}
}
