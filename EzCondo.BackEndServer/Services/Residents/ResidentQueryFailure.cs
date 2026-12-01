namespace EzCondo.BackEndServer.Services.Residents
{
	public enum ResidentQueryFailure
	{
		None = 0,
		InvalidIdentity,
		ResidentNotFound,
		InvalidRequest,
		TenantNotOperational
	}
}
