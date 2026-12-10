namespace EzCondo.BackEndServer.Contracts.Payrolls;

public sealed record ConfirmOwnPayrollRequest(
	int ExpectedPayrollVersion);
