namespace EzCondo.BackEndServer.Contracts.Payrolls
{
	public sealed record PublicPayrollDraftRequest(
		int ExpectedPayrollVersion);
}
