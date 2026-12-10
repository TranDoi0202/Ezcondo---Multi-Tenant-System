using EzCondo.BackEndServer.Contracts.Payrolls;

namespace EzCondo.BackEndServer.Services.Payrolls;

public interface IStaffPayrollQueryService
{
	Task<StaffPayrollListResult> GetOwnListAsync(
		GetOwnPayrollListRequest request,
		CancellationToken cancellationToken = default);

	Task<StaffPayrollDetailResult> GetOwnDetailAsync(
		Guid payrollDetailId,
		CancellationToken cancellationToken = default);
}
