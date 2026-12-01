namespace EzCondo.BackEndServer.Infrastructure.Contracts
{
	public sealed record StoredContractContent
	(
		Stream Content,
		long Length);
}
