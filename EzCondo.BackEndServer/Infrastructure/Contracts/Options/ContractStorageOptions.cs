namespace EzCondo.BackEndServer.Infrastructure.Contracts.Options
{
	public sealed class ContractStorageOptions
	{
		public const string SectionName = "ContractStorage";

		public string RootPath { get; set; } = "App_Data/contracts";

		public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;
	}
}
