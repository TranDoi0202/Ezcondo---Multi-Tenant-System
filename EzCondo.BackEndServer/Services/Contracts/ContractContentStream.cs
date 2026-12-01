namespace EzCondo.BackEndServer.Services.Contracts
{
	public sealed record ContractContentStream
	(
		Stream Content,
		string ContentType,
		string DownloadFileName,
		long Length);
}
