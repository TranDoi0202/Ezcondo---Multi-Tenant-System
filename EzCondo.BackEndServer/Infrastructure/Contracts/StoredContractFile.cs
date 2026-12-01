namespace EzCondo.BackEndServer.Infrastructure.Contracts
{
	public sealed record StoredContractFile
	(
		string StorageKey,
		string OriginalFileName,
		string ContentType,
		long FileSizeBytes,
		string Sha256Hash);
}
