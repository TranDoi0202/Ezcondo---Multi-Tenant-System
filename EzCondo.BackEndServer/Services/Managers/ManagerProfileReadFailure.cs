namespace EzCondo.BackEndServer.Services.Managers
{
	public enum ManagerProfileReadFailure
	{
		None = 0,
		InvalidIdentity,
		ActorNotAllowed,
		TenantNotOperational,
		ManagerNotFound,
		DataInconsistent,
		PersistenceFailure
	}
}
