using EzCondo.BackEndServer.Contracts.Payrolls;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaNotification;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using EzCondo.BackEndServer.Infrastructure.Notifications;
using EzCondo.BackEndServer.Services.Staff;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data.Common;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;

namespace EzCondo.BackEndServer.Services.Payrolls
{
	public sealed class PayrollPeriodService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor,
		ILogger<PayrollPeriodService> logger,
		INotificationService notificationService)
		: IPayrollPeriodService
	{
		public async Task<PayrollPeriodResult> CreateAsync(
			CreatePayrollPeriodRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if (request.PayrollMonth == default ||
				request.PayrollMonth.Day != 1)
			{
				return PayrollPeriodResult.Failed(
					PayrollCreateFailure.InvalidRequest);
			}

			if (!TryGetTenantIdentity(
				out var managerId,
				out var tenantId))
			{
				return PayrollPeriodResult.Failed(
					PayrollCreateFailure.InvalidIdentity);
			}

			var actorId = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.Id == managerId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active)
				.Where(x => dbcontext.UserRoles.Any(role =>
					role.UserId == x.Id &&
					role.TenantId == tenantId &&
					role.Scope == RoleScopeEnum.Tenant &&
					role.RevokedAt == null &&
					role.Role.Scope == RoleScopeEnum.Tenant &&
					!role.Role.IsDeleted &&
					role.Role.TenantId == tenantId &&
					role.Role.Code == DbInitializer.ManagerRoleCode))
				.AnyAsync(cancellationToken);

			if (!actorId)
			{
				return PayrollPeriodResult.Failed(
					PayrollCreateFailure.InvalidIdentity);
			}

			var tenantValid = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == tenantId &&
					(
						x.Status == TenantStatusEnum.Trial ||
						x.Status == TenantStatusEnum.Active
					),
					cancellationToken);

			if (!tenantValid)
			{
				return PayrollPeriodResult.Failed(
					PayrollCreateFailure.TenantNotOperational);
			}

			var payrollMonth = request.PayrollMonth;

			var periodFrom = payrollMonth;

			var periodTo = payrollMonth.AddMonths(1);

			var paymentDate = periodTo;

			var exists = await dbcontext.Payrolls
				.AsNoTracking()
				.AnyAsync(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.PayrollMonth == payrollMonth,
					cancellationToken);

			if (exists)
			{
				return PayrollPeriodResult.Failed(
					PayrollCreateFailure.PayrollPeriodAlreadyExists);
			}

			var staff = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active &&
					x.StaffStatus == StaffStatusEnum.Working)
				.Where(x => dbcontext.UserRoles.Any(role =>
					role.UserId == x.Id &&
					role.TenantId == tenantId &&
					role.Scope == RoleScopeEnum.Tenant &&
					role.RevokedAt == null &&
					!role.Role.IsDeleted &&
					role.Role.Scope == RoleScopeEnum.Tenant &&
					role.Role.TenantId == tenantId &&
					role.Role.Code == DbInitializer.StaffRoleCode))
				.OrderBy(x => x.FullName)
				.ThenBy(x => x.Id)
				.ToListAsync(cancellationToken);

			if (staff.Count == 0)
			{
				return PayrollPeriodResult.Failed(
					PayrollCreateFailure.NoEligibleStaff);
			}

			var staffIds = staff
				.Select(x => x.Id)
				.ToHashSet();

			var attendancePeriod = new DateTimeOffset(
				periodFrom.ToDateTime(
					TimeOnly.MinValue,
					DateTimeKind.Unspecified),
				TimeSpan.FromHours(7))
				.ToUniversalTime();

			var timesheets = await dbcontext.StaffTimeSheets
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					staffIds.Contains(x.StaffId) &&
					x.PayrollPeriod == attendancePeriod)
				.ToListAsync(cancellationToken);

			var timesheetByStaff = timesheets
				.ToDictionary(x => x.StaffId);

			var attendanceIssues = staff
				.Where(x =>
					!timesheetByStaff.TryGetValue(
						x.Id,
						out var timesheet) ||
					timesheet is null)
				.Select(x =>
					new PayrollDataIssue(
						x.Id,
						x.FullName,
						"missing_attendance",
						"Chưa có dữ liệu chấm công cho kỳ lương."))
				.ToArray();

			if (attendanceIssues.Length > 0)
			{
				return PayrollPeriodResult.Failed(
					PayrollCreateFailure.MissingAttendanceData,
					attendanceIssues);
			}

			var missingEmailIssues = staff
				.Where(x => String.IsNullOrWhiteSpace(x.Email))
				.Select(x =>
					new PayrollDataIssue(
						x.Id,
						x.FullName,
						"staff_email_missing",
						"Tài khoản nhân viên không có email."))
				.ToArray();

			if (missingEmailIssues.Length > 0)
			{
				return PayrollPeriodResult.Failed(
					PayrollCreateFailure.StaffEmailNotFound,
					missingEmailIssues);
			}

			await using var transaction = await dbcontext
				.Database.BeginTransactionAsync(cancellationToken);

			try
			{
				var payroll = new Payroll
				{
					Id = Guid.NewGuid(),
					TenantId = tenantId,
					CreatedBy = managerId,
					Title = $"Kỳ lương tháng {payrollMonth:MM/yyyy}",
					Status = PayrollStatusEnum.Draft,
					Version = 1,
					PayrollMonth = payrollMonth,
					PeriodFrom = periodFrom,
					PeriodTo = periodTo,
					PaymentDate = paymentDate
				};

				var totalDaysInThisMonth =
					DateTime.DaysInMonth(
						payrollMonth.Year,
						payrollMonth.Month);

				var details = new List<PayrollDetail>();

				foreach (var employee in staff)
				{
					var timesheet = timesheetByStaff[employee.Id]!;

					var monthlyBaseSalary = employee.MonthlyBaseSalary;
					var standardDailySalary = employee.StandardDailySalary;

					if (!monthlyBaseSalary.HasValue ||
						!standardDailySalary.HasValue ||
						employee.StandardWorkingDays !=
							StaffSalaryCalculator.StandardWorkingDays)
					{
						return PayrollPeriodResult.Failed(
							PayrollCreateFailure.InvalidStaffSalary,
							new[]
							{
								new PayrollDataIssue(
									employee.Id,
									employee.FullName,
									"staff_salary_missing",
									"Nhân viên chưa có cấu hình lương hợp lệ.")
							});
					}

					if (timesheet.StandardWorkingDay < 0m ||
						timesheet.StandardWorkingDay > totalDaysInThisMonth)
					{
						return PayrollPeriodResult.Failed(
							PayrollCreateFailure.InvalidAttendanceData);
					}

					var baseSalary = monthlyBaseSalary.Value;
					var dailySalary = standardDailySalary.Value;

					if (baseSalary <= 0m || dailySalary <= 0m)
					{
						return PayrollPeriodResult.Failed(
							PayrollCreateFailure.InvalidStaffSalary);
					}

					var expectedDailySalary =
						StaffSalaryCalculator.CalculateStandardDailySalary(baseSalary);

					if (dailySalary != expectedDailySalary)
					{
						return PayrollPeriodResult.Failed(
							PayrollCreateFailure.InvalidStaffSalary);
					}

					var unpaidLeaveDeduction =
						PayrollAmountCalculator.CalculateUnpaidLeaveDeduction(
							dailySalary,
							timesheet.StandardWorkingDay);

					var additionalWorkingDayAmount =
						PayrollAmountCalculator.CalculateAdditionalWorkingDayAmount(
							dailySalary,
							timesheet.StandardWorkingDay);

					var email = employee.Email?.Trim();

					if (string.IsNullOrWhiteSpace(email))
					{
						return PayrollPeriodResult.Failed(
							PayrollCreateFailure.StaffEmailNotFound);
					}

					const decimal allowance = 0m;
					const decimal deduction = 0m;
					const decimal bonus = 0m;
					const decimal penalty = 0m;

					var detail = new PayrollDetail
					{
						Id = Guid.NewGuid(),
						TenantId = tenantId,
						PayrollId = payroll.Id,
						StaffReceive = employee.Id,

						StaffFullNameSnapshot = employee.FullName,
						StaffEmailSnapshot = email,

						BaseSalary = baseSalary,
						StandardDailySalary = dailySalary,
						UnpaidLeaveDeduction = unpaidLeaveDeduction,
						Allowance = allowance,
						Deduction = deduction,
						BonusAmount = bonus,
						PenaltyAmount = penalty,

						OvertimeWeekendDays = 0m,
						OvertimeHolidayDays = 0m,
						StandardWorkingDay = timesheet.StandardWorkingDay,

						AdditionalWorkingDayAmount = additionalWorkingDayAmount,
						PaidLeaveDay = timesheet.PaidLeaveDay,
						UnpaidLeaveDay = timesheet.UnpaidLeaveDay,
						Status = PayrollDetailStatusEnum.Draft
					};

					detail.NetAmount =
						PayrollAmountCalculator.CalculateNetAmount(detail);

					details.Add(detail);
				}

				payroll.TotalBaseSalary = details.Sum(x => x.BaseSalary);

				payroll.TotalAllowance = details.Sum(x => x.Allowance);

				payroll.TotalBonus = details.Sum(x => x.BonusAmount);

				payroll.TotalDeduction = details.Sum(x => x.Deduction);

				payroll.TotalPenalty = details.Sum(x => x.PenaltyAmount);

				payroll.Netpay = details.Sum(x => x.NetAmount);

				payroll.TotalAdditionalWorkingDayAmount =
					details.Sum(x => x.AdditionalWorkingDayAmount);

				dbcontext.Payrolls.Add(payroll);
				dbcontext.PayrollDetails.AddRange(details);

				await dbcontext.SaveChangesAsync(cancellationToken);
				await transaction.CommitAsync(cancellationToken);

				var warnings = details
					.Where(x =>
						x.Allowance == 0m &&
						x.Deduction== 0m &&
						x.BonusAmount == 0m &&
						x.PenaltyAmount == 0m)
					.Select(x =>
						"Các khoản phụ cấp, khấu trừ, thưởng và phạt đang bằng 0; " +
						"Quản ly có thể cập nhật bảng lương nháp.")
					.Distinct()
					.ToArray();

				return PayrollPeriodResult.Success(
					new PayrollPeriodCreatedResponse(
						payroll.Id,
						payroll.PayrollMonth,
						payroll.PeriodFrom,
						payroll.PeriodTo,
						payroll.PaymentDate,
						payroll.Status,
						details.Count,
						payroll.TotalBaseSalary,
						payroll.TotalAllowance,
						payroll.TotalBonus,
						payroll.TotalDeduction,
						payroll.TotalPenalty,
						payroll.Netpay,
						warnings));
			}
			catch (DbUpdateException ex)
			{
				await transaction.RollbackAsync(cancellationToken);

				if (ex.InnerException is PostgresException postgres &&
					postgres.ConstraintName ==
						"ux_payrolls_tenant_payroll_month")
				{
					return PayrollPeriodResult.Failed(
						PayrollCreateFailure.PayrollPeriodAlreadyExists);
				}

				logger.LogError(
					ex,
					"Không thể tạo kỳ lương {PayrollMonth} cho chung cư {TenantId}.",
					payrollMonth,
					tenantId);

				return PayrollPeriodResult.Failed(
					PayrollCreateFailure.PersistenceFailure);
			}
		}

		public async Task<PayrollDraftUpdateResult> UpdateDetailAsync(
			Guid payrollId, 
			Guid payrollDetailId, 
			UpdatePayrollDetailRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if(payrollId == Guid.Empty ||
				payrollDetailId == Guid.Empty ||
				request.ExpectedPayrollVersion <= 0)
			{
				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.InvalidRequest);
			}

			if(!TryGetTenantIdentity(
				out var managerId,
				out var tenantId))
			{
				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.InvalidIdentity);
			}

			var managerExists = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.Id == managerId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active)
				.Where(x => dbcontext.UserRoles.Any(role =>
					role.UserId == x.Id &&
					role.TenantId == tenantId &&
					role.Scope == RoleScopeEnum.Tenant &&
					role.RevokedAt == null &&
					!role.Role.IsDeleted &&
					role.Role.Scope == RoleScopeEnum.Tenant &&
					role.Role.TenantId == tenantId &&
					role.Role.Code == DbInitializer.ManagerRoleCode))
				.AnyAsync(cancellationToken);

			if (!managerExists)
			{
				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.InvalidIdentity);
			}

			var tenantNotOperational = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == tenantId &&
					(
						x.Status == TenantStatusEnum.Trial ||
						x.Status == TenantStatusEnum.Active
					),
					cancellationToken);

			if (!tenantNotOperational)
			{
				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.TenantNotOperational);
			}

			var payroll = await dbcontext.Payrolls
				.Include(x => x.PayrollDetails)
				.SingleOrDefaultAsync(x =>
					x.Id == payrollId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
					cancellationToken);

			if(payroll is null)
			{
				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.PayrollNotFound);
			}

			if(payroll.Status != PayrollStatusEnum.Draft)
			{
				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.PayrollNotEditable);
			}

			if(request.ExpectedPayrollVersion != payroll.Version)
			{
				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.VersionConflict);
			}

			var totalDaysInThisMonth =
				DateTime.DaysInMonth(
					payroll.PayrollMonth.Year,
					payroll.PayrollMonth.Month);

			if (!IsValidRequest(
				request,
				totalDaysInThisMonth))
			{
				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.InvalidRequest);
			}

			var detail = payroll.PayrollDetails
				.SingleOrDefault(x =>
					x.Id == payrollDetailId &&
					x.TenantId == tenantId &&
					x.PayrollId == payrollId);

			if(detail is null)
			{
				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.PayrollDetailNotFound);
			}

			var allowedStatus =
				detail.Status == PayrollDetailStatusEnum.Draft ||
				detail.Status == PayrollDetailStatusEnum.EmployeeConfirmed;

			if (!allowedStatus)
			{
				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.PayrollDetailStatusNotEditable);
			}

			var previousStatus = detail.Status;

			var managerNote = string.IsNullOrWhiteSpace(request.ManagerNote)
				? null
				: request.ManagerNote.Trim();

			detail.StandardWorkingDay = request.StandardWorkingDay;

			detail.Allowance = request.Allowance;

			detail.Deduction = request.Deduction;

			detail.BonusAmount = request.BonusAmount;

			detail.PenaltyAmount = request.PenaltyAmount;

			detail.OvertimeWeekendDays = request.OvertimeWeekendDays;

			detail.OvertimeHolidayDays = request.OvertimeHolidayDays;

			detail.ManagerNote = managerNote;

			detail.AdditionalWorkingDayAmount =
				PayrollAmountCalculator.CalculateAdditionalWorkingDayAmount(
					detail.StandardDailySalary,
					detail.StandardWorkingDay);

			detail.UnpaidLeaveDeduction =
				PayrollAmountCalculator.CalculateUnpaidLeaveDeduction(
					detail.StandardDailySalary,
					detail.StandardWorkingDay);

			detail.NetAmount =
				PayrollAmountCalculator.CalculateNetAmount(detail);

			if(detail.NetAmount < 0m)
			{
				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.NetAmountNegative);
			}

			var reconfirmationRequired =
				previousStatus == PayrollDetailStatusEnum.EmployeeConfirmed;

			if (reconfirmationRequired)
			{
				detail.Status = PayrollDetailStatusEnum.Draft;
			}

			payroll.TotalBaseSalary =
				payroll.PayrollDetails.Sum(x => x.BaseSalary);

			payroll.TotalAllowance=
				payroll.PayrollDetails.Sum(x => x.Allowance);

			payroll.TotalBonus=
				payroll.PayrollDetails.Sum(x => x.BonusAmount);

			payroll.TotalDeduction=
				payroll.PayrollDetails.Sum(x => x.Deduction);

			payroll.TotalPenalty=
				payroll.PayrollDetails.Sum(x => x.PenaltyAmount);

			payroll.TotalAdditionalWorkingDayAmount =
				payroll.PayrollDetails.Sum(x => x.AdditionalWorkingDayAmount);

			payroll.Netpay =
				payroll.PayrollDetails.Sum(x => x.NetAmount);

			payroll.Version++;

			await using var transaction = await dbcontext.Database
				.BeginTransactionAsync(cancellationToken);

			try
			{
				await dbcontext.SaveChangesAsync(cancellationToken);

				await transaction.CommitAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException ex)
			{
				await transaction.RollbackAsync(cancellationToken);

				logger.LogWarning(
					ex,
					"Xung đột phiên bản khi cập nhật bảng lương {PayrollId}.",
					payrollId);

				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.VersionConflict);
			}
			catch(DbUpdateException ex)
			{
				await transaction.RollbackAsync(cancellationToken);

				logger.LogError(
					ex,
					"Không thể cập nhật bảng lương {PayrollId}, " +
						"chi tiết {PayrollDetailId}.",
					payrollId,
					payrollDetailId);

				return PayrollDraftUpdateResult.Failed(
					PayrollDraftUpdateFailure.VersionConflict);
			}

			return PayrollDraftUpdateResult.Success(
				new PayrollDetailUpdatedResponse(
					payroll.Id,
					detail.Id,
					detail.StaffReceive,
					detail.StaffFullNameSnapshot,
					detail.StaffEmailSnapshot,
					payroll.PayrollMonth,
					payroll.Status,
					detail.Status,
					detail.BaseSalary,
					detail.StandardDailySalary,
					detail.StandardWorkingDay,
					detail.PaidLeaveDay,
					detail.UnpaidLeaveDay,
					detail.AdditionalWorkingDayAmount,
					detail.UnpaidLeaveDeduction,
					detail.Allowance,
					detail.Deduction,
					detail.BonusAmount,
					detail.PenaltyAmount,
					detail.OvertimeWeekendDays,
					detail.OvertimeHolidayDays,
					detail.NetAmount,
					detail.ManagerNote,
					detail.EmployeeNote,
					payroll.Version,
					reconfirmationRequired));
		}

		public async Task<PayrollSubmitResult> SubmitAsync(
			Guid payrollId, 
			SubmitPayrollRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if(payrollId == Guid.Empty ||
				request.ExpectedPayrollVersion <= 0)
			{
				return PayrollSubmitResult.Failed(
					PayrollSubmitFailure.InvalidRequest);
			}

			if(!TryGetTenantIdentity(
				out var managerId,
				out var tenantId))
			{
				return PayrollSubmitResult.Failed(
					PayrollSubmitFailure.InvalidIdentity);
			}

			var managerExists = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.Id == managerId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active)
				.Where(x => dbcontext.UserRoles
					.Any(role =>
						role.UserId == x.Id &&
						role.TenantId == tenantId &&
						role.Scope == RoleScopeEnum.Tenant &&
						role.RevokedAt == null &&
						!role.Role.IsDeleted &&
						role.Role.Scope == RoleScopeEnum.Tenant &&
						role.Role.TenantId == tenantId &&
						role.Role.Code == DbInitializer.ManagerRoleCode))
				.AnyAsync(cancellationToken);

			if (!managerExists)
			{
				return PayrollSubmitResult.Failed(
					PayrollSubmitFailure.InvalidIdentity);
			}

			var tenantOperational = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == tenantId &&
					(
						x.Status == TenantStatusEnum.Trial ||
						x.Status == TenantStatusEnum.Active
					),
				cancellationToken);

			if (!tenantOperational)
			{
				return PayrollSubmitResult.Failed(
					PayrollSubmitFailure.TenantNotOperational);
			}

			var payroll = await dbcontext.Payrolls
				.Include(x => x.PayrollDetails)
				.SingleOrDefaultAsync(x =>
					x.Id == payrollId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
				cancellationToken);

			if(payroll is null)
			{
				return PayrollSubmitResult.Failed(
					PayrollSubmitFailure.PayrollNotFound);
			}

			if(payroll.Status != PayrollStatusEnum.Draft)
			{
				return PayrollSubmitResult.Failed(
					PayrollSubmitFailure.PayrollNotSubmittable);
			}

			if(request.ExpectedPayrollVersion != payroll.Version)
			{
				return PayrollSubmitResult.Failed(
					PayrollSubmitFailure.VersionConflict);
			}

			if(payroll.PayrollDetails.Count == 0 ||
				payroll.PayrollDetails.Any(x =>
					x.Status != PayrollDetailStatusEnum.EmployeeConfirmed))
			{
				return PayrollSubmitResult.Failed(
					PayrollSubmitFailure.DetailsNotEmployeeConfirmed);
			}

			var ownerIds = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active)
				.Where(x => dbcontext.UserRoles
					.Any(role =>
						role.UserId == x.Id &&
						role.TenantId == tenantId &&
						role.Scope == RoleScopeEnum.Tenant &&
						role.RevokedAt == null &&
						!role.Role.IsDeleted &&
						role.Role.Scope == RoleScopeEnum.Tenant &&
						role.Role.TenantId == tenantId &&
						role.Role.Code == DbInitializer.TenantAdminRoleCode))
				.Select(x => x.Id)
				.ToListAsync(cancellationToken);

			if(ownerIds.Count == 0)
			{
				return PayrollSubmitResult.Failed(
					PayrollSubmitFailure.TenantAdminNotFound);
			}

			var submittedAt = DateTimeOffset.UtcNow;

			await using var transaction = await dbcontext.Database
				.BeginTransactionAsync(cancellationToken);

			try
			{
				payroll.Status = PayrollStatusEnum.Pending_approval;
				payroll.SubmittedByManagerId = managerId;
				payroll.SubmittedAt = submittedAt;

				foreach (var detail in payroll.PayrollDetails)
				{
					detail.Status = 
						PayrollDetailStatusEnum.SubmittedForOwnerApproval;
				}

				payroll.Version++;

				var payload =
					JsonSerializer.SerializeToDocument(
						new
						{
							PayrollId = payroll.Id,
							PayrollMonth = payroll.PayrollMonth,
							DetailCount = payroll.PayrollDetails.Count,
							TotalNetpay = payroll.Netpay,
							SubmittedAt = submittedAt
						});

				foreach(var ownerId in ownerIds)
				{
					notificationService.Add(
						new Notification
						{
							Id = Guid.NewGuid(),
							TenantId = tenantId,
							RecipientUserId = ownerId,
							ActorUserId = managerId,
							Scope = NotificationScope.Tenant,
							Type = NotificationTypes.PayrollSubmittedForApproval,
							Title = "Kỳ lương cần duyệt",
							Body = $"Kỳ lương tháng " +
									$"{payroll.PayrollMonth:MM/yyyy} " +
									$"đã được Quản lý trình duyệt.",
							PayloadJson = payload,
							ReferenceType = "payroll",
							ReferenceId = payroll.Id,
							IdempotencyKey =
								$"payroll:{payroll.Id}:" +
								$"submitted_for_approval:{ownerId}",
							CreatedAt = submittedAt
						});
				}

				await dbcontext.SaveChangesAsync(cancellationToken);

				await transaction.CommitAsync(cancellationToken);
			}
			catch(DbUpdateConcurrencyException ex)
			{
				await transaction.RollbackAsync(cancellationToken);

				logger.LogWarning(
					ex,
					"Xung đột phiên bản khi kỳ lương {PayrollId}.",
					payrollId);

				return PayrollSubmitResult.Failed(
					PayrollSubmitFailure.VersionConflict);
			}
			catch(DbUpdateException ex)
				when(ex.InnerException is PostgresException postgres &&
				postgres.SqlState == PostgresErrorCodes.UniqueViolation &&
				postgres.ConstraintName == "ux_notifications_tenant_idempotency")
			{
				await transaction.RollbackAsync(cancellationToken);

				return PayrollSubmitResult.Failed(
					PayrollSubmitFailure.PersistenceFailure);
			}

			return PayrollSubmitResult.Success(
				new PayrollSubmittedResponse(
					payroll.Id,
					payroll.PayrollMonth,
					payroll.Status,
					payroll.PayrollDetails.Count,
					payroll.Netpay,
					payroll.Version,
					ownerIds.Count,
					submittedAt));
		}

		public async Task<PayrollDraftPublishResult> PublishAsync(
			Guid payrollId, 
			PublicPayrollDraftRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if(payrollId == Guid.Empty ||
				request.ExpectedPayrollVersion <= 0)
			{
				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.InvalidRequest);
			}

			if(!TryGetTenantIdentity(
				out var managerId,
				out var tenantId))
			{
				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.InvalidIdentity);
			}

			var managerExists = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.Id == managerId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active)
				.Where(x => dbcontext.UserRoles
					.Any(role =>
						role.UserId == x.Id &&
						role.TenantId == tenantId &&
						role.Scope == RoleScopeEnum.Tenant &&
						role.RevokedAt == null &&
						!role.Role.IsDeleted &&
						role.Role.Scope == RoleScopeEnum.Tenant &&
						role.Role.TenantId == tenantId &&
						role.Role.Code == DbInitializer.ManagerRoleCode))
				.AnyAsync(cancellationToken);

			if (!managerExists)
			{
				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.InvalidIdentity);
			}

			var tenantOperational = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == tenantId &&
					(
						x.Status == TenantStatusEnum.Trial ||
						x.Status == TenantStatusEnum.Active
					),
				cancellationToken);

			if (!tenantOperational)
			{
				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.TenantNotOperational);
			}

			var payroll = await dbcontext.Payrolls
				.Include(x => x.PayrollDetails)
				.SingleOrDefaultAsync(
					x =>
						x.Id == payrollId &&
						x.TenantId == tenantId &&
						!x.IsDeleted,
					cancellationToken);

			if(payroll is null)
			{
				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.PayrollNotFound);
			}

			if(payroll.Status != PayrollStatusEnum.Draft)
			{
				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.PayrollNotDraft);
			}

			if(request.ExpectedPayrollVersion != payroll.Version)
			{
				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.VersionConflict);
			}

			if(payroll.PayrollDetails.Count == 0)
			{
				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.NoPayrollDetails);
			}

			var allowedStatuses = new HashSet<PayrollDetailStatusEnum>
			{
				PayrollDetailStatusEnum.Draft,
				PayrollDetailStatusEnum.EmployeeReview,
				PayrollDetailStatusEnum.EmployeeConfirmed
			};

			if(payroll.PayrollDetails.Any(x =>
				!allowedStatuses.Contains(x.Status)))
			{
				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.InvalDetailStatus);
			}

			if(payroll.PayrollDetails.Any(x =>
				!string.IsNullOrWhiteSpace(x.EmployeeNote)))
			{
				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.EmployeeNoteNotCleared);
			}

			var staffIds = payroll.PayrollDetails
				.Select(x => x.StaffReceive)
				.ToHashSet();

			var validStaffIds = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					staffIds.Contains(x.Id) &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active)
				.Select(x => x.Id)
				.ToListAsync(cancellationToken);

			if(validStaffIds.Count != staffIds.Count)
			{
				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.StaffRecipientNotFound);
			}

			var draftPublishedAt = DateTimeOffset.UtcNow;

			await using var transaction = await dbcontext.Database
				.BeginTransactionAsync(cancellationToken);

			try
			{
				payroll.DraftPublicationVersion++;

				payroll.Version++;

				foreach(var detail in payroll.PayrollDetails)
				{
					if(detail.Status == PayrollDetailStatusEnum.Draft)
					{
						detail.Status = 
							PayrollDetailStatusEnum.EmployeeReview;
					}

					var payload = JsonSerializer.SerializeToDocument(
						new
						{
							PayrollId = payroll.Id,
							PayrollDetailId = detail.Id,
							StaffId = detail.StaffReceive,
							PayrollMonth = payroll.PayrollMonth,
							PublicationVersion = payroll.DraftPublicationVersion,
							PublishedAt = draftPublishedAt
						});

					notificationService.Add(
						new Notification
						{
							Id = Guid.NewGuid(),
							TenantId = tenantId,
							RecipientUserId = detail.StaffReceive,
							ActorUserId = managerId,
							Scope = NotificationScope.Tenant,
							Type = NotificationTypes.PayrollDraftPublished,
							Title = "Bảng lương nháp mới",
							Body = $"Bảng lương tháng " +
									$"{payroll.PayrollMonth:MM/yyyy}, " +
									$"phiên bản nháp của bạn đã được phát hành.",
							PayloadJson = payload,
							ReferenceType = "payroll",
							ReferenceId = payroll.Id,
							IdempotencyKey = $"payroll:{payroll.Id}:" +
											$"draft:{payroll.DraftPublicationVersion}:" +
											$"staff:{detail.StaffReceive}",
							CreatedAt = draftPublishedAt
						});
				}

				await dbcontext.SaveChangesAsync(cancellationToken);

				await transaction.CommitAsync(cancellationToken);
			}
			catch(DbUpdateConcurrencyException ex)
			{
				await transaction.RollbackAsync(cancellationToken);

				logger.LogWarning(
					ex,
					"Xung đột phiên bản khi phát hành nháp kỳ lương {PayrollId}.",
					payrollId);

				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.VersionConflict);
			}
			catch(DbUpdateException ex)
				when(ex.InnerException is PostgresException postgres &&
					postgres.SqlState == PostgresErrorCodes.UniqueViolation &&
					postgres.ConstraintName == "ux_notifications_tenant_idempotency")
			{
				await transaction.RollbackAsync(cancellationToken);

				return PayrollDraftPublishResult.Failed(
					PayrollDraftPublishFailure.PersistenceFailure);
			}

			return PayrollDraftPublishResult.Success(
				new PayrollDraftPublishedResponse(
					payroll.Id,
					payroll.PayrollMonth,
					payroll.Status,
					payroll.DraftPublicationVersion,
					payroll.PayrollDetails.Count,
					payroll.PayrollDetails.Count,
					payroll.Version,
					draftPublishedAt));
		}

		public async Task<PayrollApproveResult> ApproveAsync(
			Guid payrollId,
			ApprovePayrollRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if (payrollId == Guid.Empty ||
				request.ExpectedPayrollVersion <= 0)
			{
				return PayrollApproveResult.Failed(
					PayrollApproveFailure.InvalidRequest);
			}

			if (!TryGetTenantIdentity(
				out var ownerId,
				out var tenantId))
			{
				return PayrollApproveResult.Failed(
					PayrollApproveFailure.InvalidIdentity);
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
				return PayrollApproveResult.Failed(
					PayrollApproveFailure.TenantNotOperational);
			}

			var isTenantAdmin = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.Id == ownerId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active)
				.AnyAsync(x =>
					dbcontext.UserRoles.Any(role =>
						role.UserId == x.Id &&
						role.TenantId == tenantId &&
						role.Scope == RoleScopeEnum.Tenant &&
						role.RevokedAt == null &&
						!role.Role.IsDeleted &&
						role.Role.Scope == RoleScopeEnum.Tenant &&
						role.Role.TenantId == tenantId &&
						role.Role.Code == DbInitializer.TenantAdminRoleCode),
					cancellationToken);

			if (!isTenantAdmin)
			{
				return PayrollApproveResult.Failed(
					PayrollApproveFailure.InvalidIdentity);
			}

			var payroll = await dbcontext.Payrolls
				.Include(x => x.PayrollDetails)
				.SingleOrDefaultAsync(
					x =>
						x.Id == payrollId &&
						x.TenantId == tenantId &&
						!x.IsDeleted,
					cancellationToken);

			if (payroll is null)
			{
				return PayrollApproveResult.Failed(
					PayrollApproveFailure.PayrollNotFound);
			}

			if (payroll.Status == PayrollStatusEnum.Approved)
			{
				return PayrollApproveResult.Failed(
					PayrollApproveFailure.PayrollAlreadyApproved);
			}

			if (payroll.Status != PayrollStatusEnum.Pending_approval)
			{
				return PayrollApproveResult.Failed(
					PayrollApproveFailure.PayrollNotPendingApproval);
			}

			if (request.ExpectedPayrollVersion != payroll.Version)
			{
				return PayrollApproveResult.Failed(
					PayrollApproveFailure.VersionConflict);
			}

			if (payroll.PayrollDetails.Count == 0 ||
				payroll.PayrollDetails.Any(detail =>
					detail.TenantId != tenantId ||
					detail.PayrollId != payroll.Id ||
					detail.Status !=
						PayrollDetailStatusEnum.SubmittedForOwnerApproval))
			{
				return PayrollApproveResult.Failed(
					PayrollApproveFailure.DetailsNotSubmittedForApproval);
			}

			var managerId =
				payroll.SubmittedByManagerId ??
				payroll.CreatedBy;

			var managerExists = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.Id == managerId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active)
				.AnyAsync(x =>
					dbcontext.UserRoles.Any(role =>
						role.UserId == x.Id &&
						role.TenantId == tenantId &&
						role.Scope == RoleScopeEnum.Tenant &&
						role.RevokedAt == null &&
						!role.Role.IsDeleted &&
						role.Role.Scope == RoleScopeEnum.Tenant &&
						role.Role.TenantId == tenantId &&
						role.Role.Code == DbInitializer.ManagerRoleCode),
					cancellationToken);

			if (!managerExists)
			{
				return PayrollApproveResult.Failed(
					PayrollApproveFailure.ManagerRecipientNotFound);
			}

			var approvedAt = DateTimeOffset.UtcNow;

			await using var transaction =
				await dbcontext.Database.BeginTransactionAsync(
					cancellationToken);

			try
			{
				payroll.Status = PayrollStatusEnum.Approved;
				payroll.ApprovedByOwnerId = ownerId;
				payroll.ApprovedAt = approvedAt;
				payroll.Version++;

				foreach (var detail in payroll.PayrollDetails)
				{
					detail.Status = PayrollDetailStatusEnum.Approved;
				}

				var payload = JsonSerializer.SerializeToDocument(
					new
					{
						PayrollId = payroll.Id,
						TenantId = tenantId,
						PayrollMonth = payroll.PayrollMonth,
						ApprovedByOwnerId = ownerId,
						ApprovedAt = approvedAt,
						PayrollVersion = payroll.Version
					});

				notificationService.Add(
					new Notification
					{
						Id = Guid.NewGuid(),
						TenantId = tenantId,
						RecipientUserId = managerId,
						ActorUserId = ownerId,
						Scope = NotificationScope.Tenant,
						Type = NotificationTypes.PayrollApproved,
						Title = "Kỳ lương đã được phê duyệt",
						Body =
							$"Kỳ lương tháng " +
							$"{payroll.PayrollMonth:MM/yyyy} " +
							$"đã được Chủ chung cư phê duyệt.",
						PayloadJson = payload,
						ReferenceType = "payroll",
						ReferenceId = payroll.Id,
						IdempotencyKey =
							$"payroll:{payroll.Id}:approved:{managerId}",
						CreatedAt = approvedAt
					});

				await dbcontext.SaveChangesAsync(cancellationToken);

				await transaction.CommitAsync(cancellationToken);

				return PayrollApproveResult.Success(
					new PayrollApprovedResponse(
						payroll.Id,
						payroll.TenantId,
						payroll.PayrollMonth,
						payroll.Status,
						payroll.PayrollDetails.Count,
						payroll.Netpay,
						ownerId,
						approvedAt,
						payroll.Version,
						managerId,
						true));
			}
			catch (DbUpdateConcurrencyException ex)
			{
				await transaction.RollbackAsync(cancellationToken);

				logger.LogWarning(
					ex,
					"Xung đột khi duyệt kỳ lương {PayrollId}.",
					payrollId);

				return PayrollApproveResult.Failed(
					PayrollApproveFailure.VersionConflict);
			}
			catch (DbUpdateException ex)
			{
				await transaction.RollbackAsync(cancellationToken);

				logger.LogError(
					ex,
					"Không thể lưu trạng thái duyệt kỳ lương {PayrollId}.",
					payrollId);

				return PayrollApproveResult.Failed(
					PayrollApproveFailure.PersistenceFailure);
			}
		}

		public async Task<PayrollListResult> ListAsync(
			GetPayrollListRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			const int maxPageSize = 100;

			if (request.Status.HasValue &&
				!Enum.IsDefined<PayrollStatusEnum>(request.Status.Value))
			{
				return PayrollListResult.Failed(
					PayrollReadFailure.InvalidRequest);
			}

			if (request.PageNumber < 1 ||
				request.PageSize < 1 ||
				request.PageSize > maxPageSize ||
				request.Year is < 2000 or > 2100 ||
				request.Month is < 1 or > 12)
			{
				return PayrollListResult.Failed(
					PayrollReadFailure.InvalidRequest);
			}

			if (!TryGetTenantIdentity(
				out var userId,
				out var tenantId))
			{
				return PayrollListResult.Failed(
					PayrollReadFailure.InvalidIdentity);
			}

			var activeUser = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(
					x =>
						x.Id == userId &&
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.Status == UserStatusEnum.Active,
					cancellationToken);

			if (!activeUser)
			{
				return PayrollListResult.Failed(
					PayrollReadFailure.InvalidIdentity);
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
				return PayrollListResult.Failed(
					PayrollReadFailure.TenantNotOperational);
			}

			try
			{
				var query = dbcontext.Payrolls
					.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						!x.IsDeleted);

				if (request.Year.HasValue)
				{
					query = query.Where(x =>
						x.PayrollMonth.Year == request.Year.Value);
				}

				if (request.Month.HasValue)
				{
					query = query.Where(x =>
						x.PayrollMonth.Month == request.Month.Value);
				}

				if (request.Status.HasValue)
				{
					query = query.Where(x =>
						x.Status == request.Status.Value);
				}

				var totalCount = await query.CountAsync(
					cancellationToken);

				var totalPages = totalCount == 0
					? 0
					: (int)Math.Ceiling(
						totalCount / (double)request.PageSize);

				var skip = (long)(request.PageNumber - 1)
					* request.PageSize;

				if (skip > int.MaxValue)
				{
					return PayrollListResult.Failed(
						PayrollReadFailure.InvalidRequest);
				}

				var rows = await query
					.OrderByDescending(x => x.PayrollMonth)
					.ThenByDescending(x => x.CreatedAt)
					.Skip((int)skip)
					.Take(request.PageSize)
					.Select(x => new PayrollListItemResponse(
						x.Id,
						x.Title,
						x.PayrollMonth,
						x.PaymentDate,
						x.Status,
						x.Version,
						x.PayrollDetails.Count,
						x.Netpay,
						x.CreatedAt,
						x.SubmittedAt,
						x.ApprovedAt,
						x.PublishedAt))
					.ToListAsync(cancellationToken);

				return PayrollListResult.Success(
					new PayrollListResponse(
						request.PageNumber,
						request.PageSize,
						totalCount,
						totalPages,
						rows));
			}
			catch (DbException ex)
			{
				logger.LogError(
					ex,
					"Không thể đọc danh sách kỳ lương tenant {TenantId}.",
					tenantId);

				return PayrollListResult.Failed(
					PayrollReadFailure.PersistenceFailure);
			}
		}

		public async Task<PayrollReadResult> GetAsync(
	Guid payrollId,
	CancellationToken cancellationToken = default)
		{
			if (payrollId == Guid.Empty)
			{
				return PayrollReadResult.Failed(
					PayrollReadFailure.InvalidRequest);
			}

			if (!TryGetTenantIdentity(
				out var userId,
				out var tenantId))
			{
				return PayrollReadResult.Failed(
					PayrollReadFailure.InvalidIdentity);
			}

			var activeUser = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(
					x =>
						x.Id == userId &&
						x.TenantId == tenantId &&
						!x.IsDeleted &&
						x.Status == UserStatusEnum.Active,
					cancellationToken);

			if (!activeUser)
			{
				return PayrollReadResult.Failed(
					PayrollReadFailure.InvalidIdentity);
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
				return PayrollReadResult.Failed(
					PayrollReadFailure.TenantNotOperational);
			}

			try
			{
				var payroll = await dbcontext.Payrolls
					.AsNoTracking()
					.Include(x => x.PayrollDetails)
					.SingleOrDefaultAsync(
						x =>
							x.Id == payrollId &&
							x.TenantId == tenantId &&
							!x.IsDeleted,
						cancellationToken);

				if (payroll is null)
				{
					return PayrollReadResult.Failed(
						PayrollReadFailure.PayrollNotFound);
				}

				var details = payroll.PayrollDetails
					.OrderBy(x => x.StaffFullNameSnapshot)
					.ThenBy(x => x.StaffReceive)
					.Select(x =>
						new PayrollDetailReadResponse(
							x.Id,
							x.StaffReceive,
							x.StaffFullNameSnapshot,
							x.StaffEmailSnapshot,
							x.Status,
							x.BaseSalary,
							x.StandardDailySalary,
							x.StandardWorkingDay,
							x.PaidLeaveDay,
							x.UnpaidLeaveDay,
							x.AdditionalWorkingDayAmount,
							x.UnpaidLeaveDeduction,
							x.Allowance,
							x.Deduction,
							x.BonusAmount,
							x.PenaltyAmount,
							x.OvertimeWeekendDays,
							x.OvertimeHolidayDays,
							x.NetAmount,
							x.ManagerNote,
							x.EmployeeNote))
					.ToList();

				var response = new PayrollReadResponse(
					payroll.Id,
					payroll.TenantId,
					payroll.Title,
					payroll.PayrollMonth,
					payroll.PeriodFrom,
					payroll.PeriodTo,
					payroll.PaymentDate,
					payroll.Status,
					payroll.Version,
					payroll.TotalBaseSalary,
					payroll.TotalAllowance,
					payroll.TotalBonus,
					payroll.TotalDeduction,
					payroll.TotalPenalty,
					payroll.TotalAdditionalWorkingDayAmount,
					payroll.Netpay,
					payroll.CreatedBy,
					payroll.CreatedAt,
					payroll.SubmittedByManagerId,
					payroll.SubmittedAt,
					payroll.ApprovedByOwnerId,
					payroll.ApprovedAt,
					payroll.PublishedAt,
					details);

				return PayrollReadResult.Success(response);
			}
			catch (DbException ex)
			{
				logger.LogError(
					ex,
					"Không thể đọc kỳ lương {PayrollId}.",
					payrollId);

				return PayrollReadResult.Failed(
					PayrollReadFailure.PersistenceFailure);
			}
		}

		private static bool IsValidRequest(
			UpdatePayrollDetailRequest request,
			int totalDaysInThisMonth)
		{
			return request.StandardWorkingDay >= 0m &&
					request.StandardWorkingDay <= totalDaysInThisMonth &&
					request.Allowance >= 0m &&
					request.Deduction >= 0m &&
					request.BonusAmount >= 0m &&
					request.PenaltyAmount >= 0m &&
					request.OvertimeWeekendDays >= 0m &&
					request.OvertimeHolidayDays >= 0m &&
					(request.ManagerNote is null ||
					request.ManagerNote.Length <= 2000);
		}

		private bool TryGetTenantIdentity(
			out Guid userId,
			out Guid tenantId)
		{
			userId = Guid.Empty;
			tenantId = Guid.Empty;

			var principal = httpContextAccessor
				.HttpContext?
				.User;
			
			return
				Guid.TryParse(
					principal?.FindFirstValue(
						AppClaimTypes.Subject),
					out userId) &&
				Guid.TryParse(
					principal?.FindFirstValue(
						AppClaimTypes.TenantId),
					out tenantId);
		}
	}
}
