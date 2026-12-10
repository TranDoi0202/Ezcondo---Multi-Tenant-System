using EzCondo.BackEndServer.Contracts.Managers;

namespace EzCondo.BackEndServer.Services.Managers
{
	public interface IManagerProfileQueryService
	{
		Task<ManagerProfileReadResult> GetAsync(
			CancellationToken cancellationToken = default);
	}
}
