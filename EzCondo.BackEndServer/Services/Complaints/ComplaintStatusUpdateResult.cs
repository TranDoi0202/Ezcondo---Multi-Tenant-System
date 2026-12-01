using EzCondo.BackEndServer.Contracts.Complaints;

namespace EzCondo.BackEndServer.Services.Complaints
{
	public enum ComplaintStatusUpdateFailure
	{
		None,
		InvalidIdentity,
		TenantNotOperational,
		ComplaintNotFound,
		ResidentNotFound,
		InvalidTransition,
		ConcurrencyConflict
	}

	public sealed record ComplaintStatusUpdateResult(
		ComplaintStatusUpdateResponse? Value,
		ComplaintStatusUpdateFailure Failure)
	{
		public bool IsSuccess =>
			Failure == ComplaintStatusUpdateFailure.None;

		public static ComplaintStatusUpdateResult Success(
			ComplaintStatusUpdateResponse value) =>
			new(value, ComplaintStatusUpdateFailure.None);
		
		public static ComplaintStatusUpdateResult Failed(
			ComplaintStatusUpdateFailure failure) =>
			new(null, failure);
	}
}
