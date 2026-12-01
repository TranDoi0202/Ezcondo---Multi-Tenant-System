namespace EzCondo.BackEndServer.Contracts.Payrolls
{
	public sealed record CreatePayrollPeriodRequest(
		DateOnly PayrollMonth);
}
