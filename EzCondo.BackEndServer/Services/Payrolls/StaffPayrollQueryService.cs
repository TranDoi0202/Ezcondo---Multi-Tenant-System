using System.Data.Common;
using System.Security.Claims;
using EzCondo.BackEndServer.Contracts.Payrolls;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;

namespace EzCondo.BackEndServer.Services.Payrolls;

public sealed class StaffPayrollQueryService(
	ApplicationDbContext dbcontext,
	IHttpContextAccessor httpContextAccessor,
	ILogger<StaffPayrollQueryService> logger)
	: IStaffPayrollQueryService
{
	public async Task<StaffPayrollListResult> GetOwnListAsync(
		GetOwnPayrollListRequest request,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(request);

		const int maxPageNumber = 100_000;
		const int maxPageSize = 100;

		if (request.PageNumber < 1 ||
			request.PageNumber > maxPageNumber ||
			request.PageSize < 1 ||
			request.PageSize > maxPageSize ||
			(request.Year.HasValue &&
				(request.Year.Value < 1 || request.Year.Value > 9999)))
		{
			return StaffPayrollListResult.Failed(
				StaffPayrollListFailure.InvalidRequest);
		}

		if (!TryGetTenantIdentity(
			out var userId,
			out var tenantId))
		{
			return StaffPayrollListResult.Failed(
				StaffPayrollListFailure.InvalidIdentity);
		}

		var userActive = await dbcontext.Users
			.AsNoTracking()
			.AnyAsync(
				x =>
					x.Id == userId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active,
				cancellationToken);

		if (!userActive)
		{
			return StaffPayrollListResult.Failed(
				StaffPayrollListFailure.InvalidIdentity);
		}

		var tenantOperational = await dbcontext.Tenants
			.AsNoTracking()
			.AnyAsync(
				x =>
					x.Id == tenantId &&
					(
						x.Status == TenantStatusEnum.Trial ||
						x.Status == TenantStatusEnum.Active),
				cancellationToken);

		if (!tenantOperational)
		{
			return StaffPayrollListResult.Failed(
				StaffPayrollListFailure.TenantNotOperational);
		}

		var query =
			from detail in dbcontext.PayrollDetails.AsNoTracking()
			join payroll in dbcontext.Payrolls.AsNoTracking()
				on new
				{
					detail.TenantId,
					PayrollId = detail.PayrollId
				}
				equals new
				{
					payroll.TenantId,
					PayrollId = payroll.Id
				}
			where detail.TenantId == tenantId &&
				detail.StaffReceive == userId &&
				detail.Status == PayrollDetailStatusEnum.Approved &&
				!payroll.IsDeleted &&
				payroll.Status == PayrollStatusEnum.Published &&
				payroll.PublishedAt != null
			select new
			{
				PayrollId = payroll.Id,
				PayrollDetailId = detail.Id,
				payroll.Title,
				payroll.PayrollMonth,
				payroll.PeriodFrom,
				payroll.PeriodTo,
				payroll.PaymentDate,
				detail.BaseSalary,
				detail.Allowance,
				detail.BonusAmount,
				detail.Deduction,
				detail.PenaltyAmount,
				detail.OvertimeWeekendDays,
				detail.OvertimeHolidayDays,
				detail.NetAmount,
				PublishedAt = payroll.PublishedAt!.Value
			};

		if (request.Year.HasValue)
		{
			var yearStart = new DateOnly(request.Year.Value, 1, 1);
			var nextYear = request.Year.Value == 9999
				? DateOnly.MaxValue
				: yearStart.AddYears(1);

			query = query.Where(x =>
				x.PayrollMonth >= yearStart &&
				x.PayrollMonth < nextYear);
		}

		int totalCount;

		try
		{
			totalCount = await query.CountAsync(cancellationToken);
		}
		catch (DbException ex)
		{
			logger.LogError(
				ex,
				"Không thể đếm bảng lương đã phát hành của nhân viên {UserId} trong tenant {TenantId}.",
				userId,
				tenantId);

			return StaffPayrollListResult.Failed(
				StaffPayrollListFailure.PersistenceFailure);
		}
		var totalPages = totalCount == 0
			? 0
			: (int)Math.Ceiling(
				totalCount / (double)request.PageSize);

		if (totalCount == 0 || request.PageNumber > totalPages)
		{
			return StaffPayrollListResult.Success(
				new OwnPayrollListResponse(
					request.PageNumber,
					request.PageSize,
					totalCount,
					totalPages,
					Array.Empty<OwnPayrollListItemResponse>()));
		}

		var skipLong =
			((long)request.PageNumber - 1L) * request.PageSize;

		if (skipLong > int.MaxValue)
		{
			return StaffPayrollListResult.Failed(
				StaffPayrollListFailure.InvalidRequest);
		}

		try
		{
			var rows = await query
				.OrderByDescending(x => x.PayrollMonth)
				.ThenByDescending(x => x.PublishedAt)
				.ThenByDescending(x => x.PayrollId)
				.Skip((int)skipLong)
				.Take(request.PageSize)
				.ToListAsync(cancellationToken);

			var items = rows
				.Select(x =>
					new OwnPayrollListItemResponse(
						x.PayrollId,
						x.PayrollDetailId,
						x.Title,
						x.PayrollMonth,
						x.PeriodFrom,
						x.PeriodTo,
						x.PaymentDate,
						x.BaseSalary,
						x.Allowance,
						x.BonusAmount,
						x.Deduction,
						x.PenaltyAmount,
						x.OvertimeWeekendDays,
						x.OvertimeHolidayDays,
						x.NetAmount,
						x.PublishedAt))
				.ToList();

			return StaffPayrollListResult.Success(
				new OwnPayrollListResponse(
					request.PageNumber,
					request.PageSize,
					totalCount,
					totalPages,
					items));
		}
		catch (DbException ex)
		{
			logger.LogError(
				ex,
				"Không thể tải bảng lương đã phát hành của nhân viên {UserId} trong tenant {TenantId}.",
				userId,
				tenantId);

			return StaffPayrollListResult.Failed(
				StaffPayrollListFailure.PersistenceFailure);
		}
	}

	public async Task<StaffPayrollDetailResult> GetOwnDetailAsync(
		Guid payrollDetailId,
		CancellationToken cancellationToken = default)
	{
		if (payrollDetailId == Guid.Empty)
		{
			return StaffPayrollDetailResult.Failed(
				StaffPayrollDetailFailure.InvalidRequest);
		}

		// Danh tính chỉ lấy từ JWT, không nhận staffId từ client.
		if (!TryGetTenantIdentity(
			out var userId,
			out var tenantId))
		{
			return StaffPayrollDetailResult.Failed(
				StaffPayrollDetailFailure.InvalidIdentity);
		}

		try
		{
			var userActive = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(
					x =>
						x.Id == userId &&
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.Status == UserStatusEnum.Active,
					cancellationToken);

			if (!userActive)
			{
				return StaffPayrollDetailResult.Failed(
					StaffPayrollDetailFailure.InvalidIdentity);
			}

			var tenantOperational = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(
					x =>
						x.Id == tenantId &&
						(
							x.Status == TenantStatusEnum.Trial ||
							x.Status == TenantStatusEnum.Active),
					cancellationToken);

			if (!tenantOperational)
			{
				return StaffPayrollDetailResult.Failed(
					StaffPayrollDetailFailure.TenantNotOperational);
			}

			// Cùng điều kiện hiển thị với GetOwnListAsync: chỉ phiếu
			// của chính người gọi, kỳ lương đã phát hành, dòng đã duyệt.
			var row = await (
				from detail in dbcontext.PayrollDetails.AsNoTracking()
				join payroll in dbcontext.Payrolls.AsNoTracking()
					on new
					{
						detail.TenantId,
						PayrollId = detail.PayrollId
					}
					equals new
					{
						payroll.TenantId,
						PayrollId = payroll.Id
					}
				where detail.Id == payrollDetailId &&
					detail.TenantId == tenantId &&
					detail.StaffReceive == userId &&
					detail.Status == PayrollDetailStatusEnum.Approved &&
					!payroll.IsDeleted &&
					payroll.Status == PayrollStatusEnum.Published &&
					payroll.PublishedAt != null
				select new
				{
					PayrollId = payroll.Id,
					PayrollDetailId = detail.Id,
					payroll.Title,
					payroll.PayrollMonth,
					payroll.PeriodFrom,
					payroll.PeriodTo,
					payroll.PaymentDate,
					payroll.PublishedAt,
					detail.Status,
					detail.BaseSalary,
					detail.StandardDailySalary,
					detail.StandardWorkingDay,
					detail.PaidLeaveDay,
					detail.UnpaidLeaveDay,
					detail.AdditionalWorkingDayAmount,
					detail.UnpaidLeaveDeduction,
					detail.Allowance,
					detail.BonusAmount,
					detail.Deduction,
					detail.PenaltyAmount,
					detail.OvertimeWeekendDays,
					detail.OvertimeHolidayDays,
					detail.NetAmount,
					detail.ManagerNote,
					detail.EmployeeNote
				})
				.SingleOrDefaultAsync(cancellationToken);

			// Không tồn tại hoặc không thuộc người gọi đều trả NotFound
			// để không làm lộ sự tồn tại của phiếu lương người khác.
			if (row is null || row.PublishedAt is null)
			{
				return StaffPayrollDetailResult.Failed(
					StaffPayrollDetailFailure.NotFound);
			}

			var weekendOvertime =
				PayrollAmountCalculator.CalculateWeekendOvertime(
					row.StandardDailySalary,
					row.OvertimeWeekendDays);

			var holidayOvertime =
				PayrollAmountCalculator.CalculateHolidayOvertime(
					row.StandardDailySalary,
					row.OvertimeHolidayDays);

			var totalEarnings =
				row.BaseSalary
				+ row.AdditionalWorkingDayAmount
				+ row.Allowance
				+ weekendOvertime
				+ holidayOvertime
				+ row.BonusAmount;

			var totalDeductions =
				row.UnpaidLeaveDeduction
				+ row.Deduction
				+ row.PenaltyAmount;

			return StaffPayrollDetailResult.Success(
				new OwnPayrollDetailResponse(
					row.PayrollId,
					row.PayrollDetailId,
					row.Title,
					row.PayrollMonth,
					row.PeriodFrom,
					row.PeriodTo,
					row.PaymentDate,
					row.PublishedAt.Value,
					row.Status.ToString(),
					row.BaseSalary,
					row.StandardDailySalary,
					row.StandardWorkingDay,
					row.PaidLeaveDay,
					row.UnpaidLeaveDay,
					row.AdditionalWorkingDayAmount,
					row.UnpaidLeaveDeduction,
					row.Allowance,
					row.BonusAmount,
					row.Deduction,
					row.PenaltyAmount,
					row.OvertimeWeekendDays,
					row.OvertimeHolidayDays,
					weekendOvertime,
					holidayOvertime,
					totalEarnings,
					totalDeductions,
					row.NetAmount,
					row.ManagerNote,
					row.EmployeeNote));
		}
		catch (DbException ex)
		{
			// Không ghi số tiền vào log.
			logger.LogError(
				ex,
				"Không thể tải chi tiết bảng lương {PayrollDetailId} của nhân viên {UserId} trong tenant {TenantId}.",
				payrollDetailId,
				userId,
				tenantId);

			return StaffPayrollDetailResult.Failed(
				StaffPayrollDetailFailure.PersistenceFailure);
		}
	}

	private bool TryGetTenantIdentity(
		out Guid userId,
		out Guid tenantId)
	{
		userId = Guid.Empty;
		tenantId = Guid.Empty;

		var principal = httpContextAccessor.HttpContext?.User;

		return
			Guid.TryParse(
				principal?.FindFirstValue(AppClaimTypes.Subject),
				out userId) &&
			Guid.TryParse(
				principal?.FindFirstValue(AppClaimTypes.TenantId),
				out tenantId);
	}
}
