using EzCondo.BackEndServer.Contracts.Payrolls;

namespace EzCondo.BackEndServer.Services.Payrolls;

public interface IStaffPayrollConfirmationService
{
	Task<StaffPayrollConfirmationResult> ConfirmOwnAsync(
		Guid payrollDetailId,
		ConfirmOwnPayrollRequest request,
		CancellationToken cancellationToken = default);
}
