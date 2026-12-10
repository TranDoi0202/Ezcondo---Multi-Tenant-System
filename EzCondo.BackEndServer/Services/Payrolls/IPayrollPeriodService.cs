using EzCondo.BackEndServer.Contracts.Payrolls;

namespace EzCondo.BackEndServer.Services.Payrolls
{
	public interface IPayrollPeriodService
	{
		Task<PayrollPeriodResult> CreateAsync(
			CreatePayrollPeriodRequest request,
			CancellationToken cancellationToken = default);

		Task<PayrollDraftUpdateResult> UpdateDetailAsync(
			Guid payrollId,
			Guid payrollDetailId,
			UpdatePayrollDetailRequest request,
			CancellationToken cancellationToken = default);

		Task<PayrollSubmitResult> SubmitAsync(
			Guid payrollId,
			SubmitPayrollRequest request,
			CancellationToken cancellationToken = default);

		Task<PayrollDraftPublishResult> PublishAsync(
			Guid payrollId,
			PublicPayrollDraftRequest request,
			CancellationToken cancellationToken = default);

		Task<PayrollApproveResult> ApproveAsync(
			Guid payrollId,
			ApprovePayrollRequest request,
			CancellationToken cancellationToken = default);

		Task<PayrollListResult> ListAsync(
			GetPayrollListRequest request,
			CancellationToken cancellationToken = default);

		Task<PayrollReadResult> GetAsync(
			Guid payrollId,
			CancellationToken cancellationToken = default);
	}
}
