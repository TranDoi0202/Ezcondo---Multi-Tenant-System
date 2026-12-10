namespace EzCondo.BackEndServer.Services.Authentication
{
	public enum LogoutFailure
	{
		None,
		UserNotFound,
		SessionNotFound,
		PersistenceFailure
	}
}
