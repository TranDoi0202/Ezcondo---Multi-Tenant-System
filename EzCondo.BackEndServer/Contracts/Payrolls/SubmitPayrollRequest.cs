namespace EzCondo.BackEndServer.Contracts.Payrolls
{
	public sealed record SubmitPayrollRequest(
		int ExpectedPayrollVersion);
}
