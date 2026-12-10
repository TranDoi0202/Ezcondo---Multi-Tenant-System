using EzCondo.BackEndServer.Contracts.ManagementReports;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaNotification;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Notifications;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using System.Text.Json;

namespace EzCondo.BackEndServer.Services.ManagementReports
{
	public sealed class TenantManagementReportService(
		ApplicationDbContext dbcontext,
		ICurrentIdentityContext currentIdentityContext,
		INotificationService notificationService,
		ILogger<TenantManagementReportService> logger)
		: ITenantManagementReportService
	{
		public async Task<CreateTenantManagementReportResult> CreateDraftAsync(
			CreateTenantManagementReportRequest request, 
			CancellationToken cancellationToken = default)
		{
			CurrentIdentity identity;

			try
			{
				identity = currentIdentityContext.GetRequired();
			}
			catch(UnauthorizedAccessException ex)
			{
				logger.LogWarning(
					ex,
					"Không xác định được danh tính khi tạo báo cáo.");

				return CreateTenantManagementReportResult.Failed(
					CreateTenantManagementReportFailure.InvalidIdentity);
			}

			if(identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is null)
			{
				return CreateTenantManagementReportResult.Failed(
					CreateTenantManagementReportFailure.InvalidIdentity);
			}

			DateOnly periodFrom;
			DateOnly periodTo;

			try
			{
				(periodFrom, periodTo) =
					ManagementReportPeriod.ForQuarter(
						request.year,
						request.Quarter);
			}
			catch (ArgumentOutOfRangeException)
			{
				return CreateTenantManagementReportResult.Failed(
					CreateTenantManagementReportFailure.InvalidPeriod);
			}

			var tenantId = identity.TenantId.Value;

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
				return CreateTenantManagementReportResult.Failed(
					CreateTenantManagementReportFailure.TenantNotOperational);
			}

			var existed = await dbcontext.TenantManagementReports
				.AsNoTracking()
				.AnyAsync(x =>
					x.TenantId == tenantId &&
					x.Year == request.year &&
					x.Quarter == request.Quarter,
				cancellationToken);

			if (existed)
			{
				return CreateTenantManagementReportResult.Failed(
					CreateTenantManagementReportFailure.DuplicateQuarter);
			}

			var asOf = DateTimeOffset.UtcNow;

			try
			{
				var staff = await CalculateStaffAsync(
					tenantId,
					periodFrom,
					periodTo,
					cancellationToken);

				var financial = await CalculateFinancialAsync(
					tenantId,
					periodFrom,
					periodTo,
					cancellationToken);

				var population = await CalculatePopulationAsync(
					tenantId,
					periodFrom,
					periodTo,
					asOf,
					cancellationToken);

				var report = new TenantManagementReport
				{
					Id = Guid.NewGuid(),
					TenantId = tenantId,
					Year = request.year,
					Quarter = request.Quarter,
					PeriodFrom = periodFrom,
					PeriodTo = periodTo,
					AsOf = asOf,
					Status = TenantManagementReportStatusEnum.Draft,

					WorkingStaffCount = staff.WorkingStaffCount,
					ManagerCount = staff.ManagerCount,
					StaffCount = staff.StaffCount,
					NewlyActivatedStaffCount = staff.NewlyActivatedStaffCount,
					ResignedStaffCount = null,
					UnknownEmploymentDateCount = staff.UnknownEmploymentDateCount,

					BilledAmount = financial.BilledAmount,
					CollectedAmount = financial.CollectedAmount,
					OutstandingAmount = financial.OutstandingAmount,
					PayrollExpenseAmount = financial.PayrollExpenseAmount,
					ManualExpenseAmount = null,
					ProfitAmount = null,
					IsFinanceDataComplete = false,

					ActiveResidentAccountCount = population.ActiveResidentAccountCount,
					ActiveResidentContractCount = population.ActiveResidentContractCount,
					OccupiedApartmentCount = population.OccupiedApartmentCount,
					ActualResidentCount = population.ActualResidentCount,
					NewResidentAccountCount = population.NewResidentAccountCount,
					NewContractCount = population.NewContractCount,
					EndedContractCount = population.EndedContractCount,
					PopulationHistoryChangeCount =
						population.PopulationHistoryChangeCount,
					IsPopulationDataComplete = population.IsPopulationDataComplete,

					CreatedByManagerId = identity.UserId,
					CreatedAt = asOf
				};

				dbcontext.TenantManagementReports.Add(report);

				await dbcontext.SaveChangesAsync(cancellationToken);

				return CreateTenantManagementReportResult.Success(ToResponse(report));
			}
			catch(DbUpdateException ex)
			{
				logger.LogError(
					ex,
					"Không thể lưu báo cáo chung cư {TenantId}.",
					tenantId);

				return CreateTenantManagementReportResult.Failed(
					CreateTenantManagementReportFailure.PersistenceFailure);
			}
			catch(DbException ex)
			{
				logger.LogError(
					ex,
					"Lỗi cơ sở dữ liệu khi tạo bao cáo chung cư {TenantId}.",
					tenantId);

				return CreateTenantManagementReportResult.Failed(
					CreateTenantManagementReportFailure.PersistenceFailure);
			}
		}

		public async Task<UpdateTenantManagementReportResult> UpdateDraftAsync(
			Guid reportId, 
			UpdateTenantManagementReportRequest request, 
			CancellationToken cancellationToken = default)
		{
			CurrentIdentity identity;

			try
			{
				identity = currentIdentityContext.GetRequired();
			}
			catch(UnauthorizedAccessException ex)
			{
				logger.LogWarning(
					ex,
					"Không xác định được danh tính khi cập nhật báo cáo.");

				return UpdateTenantManagementReportResult.Failed(
					UpdateTenantManagementReportFailure.InvalidIdentity);
			}

			if(identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is null)
			{
				return UpdateTenantManagementReportResult.Failed(
					UpdateTenantManagementReportFailure.InvalidIdentity);
			}

			if(request.ManualResignedStaffCount is < 0 ||
				request.ManualActualResidentCount is < 0)
			{
				return UpdateTenantManagementReportResult.Failed(
					UpdateTenantManagementReportFailure.InvalidManualValue);
			}

			var tenantId = identity.TenantId.Value;

			var tenantOperational = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(
					x => x.Id == tenantId &&
						(x.Status == TenantStatusEnum.Trial ||
						 x.Status == TenantStatusEnum.Active),
					cancellationToken);

			if (!tenantOperational)
			{
				return UpdateTenantManagementReportResult.Failed(
					UpdateTenantManagementReportFailure.TenantNotOperational);
			}

			try
			{
				var report = await dbcontext.TenantManagementReports
				.Include(x => x.Expenses)
				.SingleOrDefaultAsync(x =>
					x.Id == reportId &&
					x.TenantId == tenantId,
				cancellationToken);

				if (report is null)
				{
					return UpdateTenantManagementReportResult.Failed(
						UpdateTenantManagementReportFailure.ReportNotFound);
				}

				if (report.Status != TenantManagementReportStatusEnum.Draft)
				{
					return UpdateTenantManagementReportResult.Failed(
						UpdateTenantManagementReportFailure.ReportNotDraft);
				}

				if (request.ManualResignedStaffCount is not null &&
					report.ResignedStaffCount is not null)
				{
					return UpdateTenantManagementReportResult.Failed(
						UpdateTenantManagementReportFailure.InvalidManualValue);
				}

				if (request.ManualActualResidentCount is not null &&
					report.ActualResidentCount is not null)
				{
					return UpdateTenantManagementReportResult.Failed(
						UpdateTenantManagementReportFailure.InvalidManualValue);
				}

				if (request.ManualResignedStaffCount is not null)
				{
					report.ManualResignedStaffCount =
						request.ManualResignedStaffCount;
				}

				if(request.ManualActualResidentCount is not null)
				{
					report.ManualActualResidentCount =
						request.ManualActualResidentCount;
				}

				if (request.ManagerNote?.Length > 2000)
				{
					return UpdateTenantManagementReportResult.Failed(
						UpdateTenantManagementReportFailure.InvalidManualValue);
				}

				report.ManagerNote = request.ManagerNote;
				report.UpdatedByManagerId = identity.UserId;
				report.UpdatedAt = DateTimeOffset.UtcNow;

				if(request.Expenses is not null)
				{
					foreach(var expense in request.Expenses)
					{
						if(string.IsNullOrWhiteSpace(expense.Category) ||
							expense.Category.Length > 100 ||
							expense.Amount <= 0 ||
							expense.OccurredOn < report.PeriodFrom ||
							expense.OccurredOn > report.PeriodTo ||
							expense.Description?.Length > 1000)
						{
							return UpdateTenantManagementReportResult.Failed(
								UpdateTenantManagementReportFailure.InvalidExpense);
						}
					}

					dbcontext.TenantManagementReportExpenses
						.RemoveRange(report.Expenses);

					report.Expenses.Clear();

					foreach(var expense in request.Expenses)
					{
						report.Expenses.Add(
							new TenantManagementReportExpense
							{
								Id = Guid.NewGuid(),
								TenantId = tenantId,
								ReportId = report.Id,
								Category = expense.Category.Trim(),
								Amount = expense.Amount,
								OccurredOn = expense.OccurredOn,
								Description = expense.Description?.Trim(),
								CreatedByManagerId = identity.UserId,
								CreatedAt = DateTimeOffset.UtcNow
							});
					}

					report.ManualExpenseAmount = request.Expenses.Count == 0
						? 0m
						: request.Expenses.Sum(x => x.Amount);	
				}

				report.IsFinanceDataComplete =
					report.BilledAmount.HasValue &&
					report.CollectedAmount.HasValue &&
					report.OutstandingAmount.HasValue &&
					report.PayrollExpenseAmount.HasValue &&
					report.ManualExpenseAmount.HasValue;

				report.ProfitAmount = report.IsFinanceDataComplete
					? report.CollectedAmount!.Value
						- report.PayrollExpenseAmount!.Value
						- report.ManualExpenseAmount!.Value
					: null;

				report.IsPopulationDataComplete =
					report.ActualResidentCount.HasValue ||
					report.ManualActualResidentCount.HasValue;

				report.MissingDataNote = BuildMissingDataNote(report);

				await dbcontext.SaveChangesAsync(cancellationToken);

				return UpdateTenantManagementReportResult.Success(ToResponse(report));
			}
			catch(DbUpdateConcurrencyException ex)
			{
				logger.LogWarning(
					ex,
					"Xung đột khi cập nhật báo cáo {ReportId}.",
					reportId);

				return UpdateTenantManagementReportResult.Failed(
					UpdateTenantManagementReportFailure.ConcurrencyConflict);
			}
			catch(DbUpdateException ex)
			{
				logger.LogError(
					ex,
					"Không thể lưu báo cáo {ReportId}.",
					reportId);

				return UpdateTenantManagementReportResult.Failed(
					UpdateTenantManagementReportFailure.PersistenceFailure);
			}
			catch(DbException ex)
			{
				logger.LogError(
					ex,
					"Lỗi cơ sở dữ liệu khi cập nhật báo cáo {ReportId}.",
					reportId);

				return UpdateTenantManagementReportResult.Failed(
					UpdateTenantManagementReportFailure.PersistenceFailure);
			}
		}

		public async Task<SubmitTenantManagementReportResult> SubmitAsync(
			Guid reportId, 
			CancellationToken cancellationToken = default)
		{
			CurrentIdentity identity;

			try
			{
				identity = currentIdentityContext.GetRequired();
			}
			catch(UnauthorizedAccessException ex)
			{
				logger.LogWarning(
					ex,
					"Không xác định được danh tính khi gửi báo cáo {ReportId}.",
					reportId);

				return SubmitTenantManagementReportResult.Failed(
					SubmitTenantManagementReportFailure.InvalidIdentity);
			}

			if(identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is null)
			{
				return SubmitTenantManagementReportResult.Failed(
					SubmitTenantManagementReportFailure.InvalidIdentity);
			}

			var tenantId = identity.TenantId.Value;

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
				return SubmitTenantManagementReportResult.Failed(
					SubmitTenantManagementReportFailure.TenantNotOperational);
			}

			var report = await dbcontext.TenantManagementReports
				.SingleOrDefaultAsync(x =>
					x.Id == reportId &&
					x.TenantId == tenantId,
				cancellationToken);

			if(report is null)
			{
				return SubmitTenantManagementReportResult.Failed(
					SubmitTenantManagementReportFailure.ReportNotFound);
			}

			if(report.Status ==
				TenantManagementReportStatusEnum.Submitted)
			{
				return SubmitTenantManagementReportResult.Failed(
					SubmitTenantManagementReportFailure.ReportAlreadySubmitted);
			}

			if(report.Status != TenantManagementReportStatusEnum.Draft)
			{
				return SubmitTenantManagementReportResult.Failed(
					SubmitTenantManagementReportFailure.ReportNotDraft);
			}

			var ownerIds = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active)
				.Where(x =>
					dbcontext.UserRoles.Any(r =>
						r.UserId == x.Id &&
						r.TenantId == tenantId &&
						r.Scope == RoleScopeEnum.Tenant &&
						r.RevokedAt == null &&
						!r.Role.IsDeleted &&
						r.Role.Scope == RoleScopeEnum.Tenant &&
						r.Role.TenantId == tenantId &&
						r.Role.Code == DbInitializer.TenantAdminRoleCode))
				.Select(x => x.Id)
				.ToListAsync(cancellationToken);

			if(ownerIds.Count == 0)
			{
				return SubmitTenantManagementReportResult.Failed(
					SubmitTenantManagementReportFailure.OwnerNotFound);
			}

			var submittedAt = DateTimeOffset.UtcNow;

			var isPartial =
				!report.IsFinanceDataComplete ||
				!report.IsPopulationDataComplete ||
				(!report.ResignedStaffCount.HasValue &&
				!report.ManualResignedStaffCount.HasValue);

			await using var transaction = 
				await dbcontext.Database.BeginTransactionAsync(cancellationToken);

			try
			{
				report.Status = TenantManagementReportStatusEnum.Submitted;

				report.SubmittedByManagerId = identity.UserId;

				report.SubmittedAt = submittedAt;

				report.UpdatedByManagerId = identity.UserId;
				report.UpdatedAt = submittedAt;

				var payload = JsonSerializer.SerializeToDocument(
					new
					{
						ReportId = report.Id,
						TenantId = tenantId,
						Year = report.Year,
						Quarter = report.Quarter,
						PeriodFrom = report.PeriodFrom,
						PeriodTo = report.PeriodTo,
						SubmittedAt = submittedAt,
						IsPartial = isPartial
					});

				foreach(var ownerId in ownerIds)
				{
					notificationService.Add(
						new Notification
						{
							Id = Guid.NewGuid(),
							TenantId = tenantId,
							RecipientUserId = ownerId,
							ActorUserId = identity.UserId,
							Scope = NotificationScope.Tenant,
							Type = NotificationTypes.ManagementReportSubmitted,
							Title = "Có báo cáo vận hành mới",
							Body = $"Báo cáo vận hành quý " +
									$"{report.Quarter}/{report.Year} " +
									$"đã được quản lý gửi đến.",
							PayloadJson = payload,
							ReferenceType = "tenant_management_report",
							ReferenceId = report.Id,
							IdempotencyKey = $"management-report:{report.Id}:" +
											$"submitted:{ownerId}",
							CreatedAt = submittedAt
						});
				}

				await dbcontext.SaveChangesAsync(cancellationToken);

				await transaction.CommitAsync(cancellationToken);

				return SubmitTenantManagementReportResult.Success(
					new SubmitTenantManagementReportResponse(
						report.Id,
						report.TenantId,
						report.Year,
						report.Quarter,
						report.Status.ToString(),
						submittedAt,
						ownerIds.Count,
						isPartial));
			}
			catch(DbUpdateConcurrencyException ex)
			{
				await transaction.RollbackAsync(cancellationToken);

				logger.LogWarning(
					ex,
					"Xung đột khi gửi báo cáo {ReportId}.",
					reportId);

				return SubmitTenantManagementReportResult.Failed(
					SubmitTenantManagementReportFailure.ConcurrencyConflict);
			}
			catch(DbUpdateException ex)
			{
				await transaction.RollbackAsync(cancellationToken);

				logger.LogError(
					ex,
					"Không thể lưu trạng thái gửi báo cáo {ReportId}.",
					reportId);

				return SubmitTenantManagementReportResult.Failed(
					SubmitTenantManagementReportFailure.PersistenceFailure);
			}
			catch(DbException ex)
			{
				await transaction.RollbackAsync(cancellationToken);

				logger.LogError(
					ex,
					"Lỗi cơ sở dữ liệu khi gửi báo cáo {ReportId}.",
					reportId);

				return SubmitTenantManagementReportResult.Failed(
					SubmitTenantManagementReportFailure.PersistenceFailure);
			}
		}

		public async Task<ListTenantManagementReportResult> ListAsync(
			GetTenantManagementReportListRequest request, 
			CancellationToken cancellationToken = default)
		{
			const int maxPageNumber = 100_000;
			const int maxPageSize = 100;

			if(request.PageNumber < 1 ||
				request.PageNumber > maxPageNumber ||
				request.PageSize < 1 ||
				request.PageSize > maxPageSize)
			{
				return ListTenantManagementReportResult.Failed(
					ListTenantManagementReportFailure.InvalidRequest);
			}

			if(request.Year is < 2000 or > 2100 ||
				request.Quarter is < 1 or > 4)
			{
				return ListTenantManagementReportResult.Failed(
					ListTenantManagementReportFailure.InvalidRequest);
			}

			CurrentIdentity identity;

			try
			{
				identity = currentIdentityContext.GetRequired();
			}
			catch(UnauthorizedAccessException ex)
			{
				logger.LogWarning(
					ex,
					"Không xác định được danh tính khi xem danh sách báo cáo.");

				return ListTenantManagementReportResult.Failed(
					ListTenantManagementReportFailure.InvalidIdentity);
			}

			if(identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is null)
			{
				return ListTenantManagementReportResult.Failed(
					ListTenantManagementReportFailure.InvalidIdentity);
			}

			var tenantId = identity.TenantId.Value;

			var tenantOperational = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == tenantId &&
					(
						x.Status == TenantStatusEnum.Trial ||
						x.Status == TenantStatusEnum.Active),
					cancellationToken);

			if (!tenantOperational)
			{
				return ListTenantManagementReportResult.Failed(
					ListTenantManagementReportFailure.TenantNotOperational);
			}

			try
			{
				var query = dbcontext.TenantManagementReports
					.AsNoTracking()
					.Where(x =>
						x.TenantId == tenantId &&
						(
							x.Status != TenantManagementReportStatusEnum.Draft ||
							x.CreatedByManagerId == identity.UserId
						));

				if (request.Year.HasValue)
				{
					query = query.Where(x =>
							x.Year == request.Year.Value);
				}

				if (request.Quarter.HasValue)
				{
					query = query.Where(x =>
						x.Quarter == request.Quarter.Value);
				}

				var totalCount = await query.CountAsync(cancellationToken);

				var totalPages = totalCount == 0
					? 0
					: (int)Math.Ceiling(totalCount / (double)request.PageSize);

				if(totalCount == 0 ||
					request.PageNumber > totalPages)
				{
					return ListTenantManagementReportResult.Success(
						new TenantManagementReportListResponse(
							request.PageNumber,
							request.PageSize,
							totalCount,
							totalPages,
							Array.Empty<TenantManagementReportSummaryResponse>()));
				}

				var skip = (request.PageNumber - 1) * request.PageSize;

				var rows = await query
					.OrderByDescending(x => x.Year)
					.ThenByDescending(x => x.Quarter)
					.Skip(skip)
					.Take(request.PageSize)
					.Select(x => new ReportSummaryRow(
						x.Id,
						x.Year,
						x.Quarter,
						x.PeriodFrom,
						x.PeriodTo,
						x.Status,
						x.AsOf,
						x.SubmittedAt,
						x.CollectedAmount,
						x.ProfitAmount,
						x.WorkingStaffCount,
						x.ActiveResidentAccountCount,
						x.IsFinanceDataComplete,
						x.IsPopulationDataComplete,
						x.ResignedStaffCount,
						x.ManualResignedStaffCount,
						x.ActualResidentCount,
						x.ManualActualResidentCount,
						x.MissingDataNote))
					.ToListAsync(cancellationToken);

				var items = rows
					.Select(x => new TenantManagementReportSummaryResponse(
						x.Id,
						x.Year,
						x.Quarter,
						x.PeriodFrom,
						x.PeriodTo,
						x.Status.ToString(),
						x.AsOf,
						x.SubmittedAt,
						x.CollectedAmount,
						x.ProfitAmount,
						x.WorkingStaffCount,
						x.ActiveResidentAccountCount,
						IsPartial(x),
						x.MissingDataNote))
					.ToArray();

				return ListTenantManagementReportResult.Success(
					new TenantManagementReportListResponse(
						request.PageNumber,
						request.PageSize,
						totalCount,
						totalPages,
						items));
			}
			catch(DbException ex)
			{
				logger.LogError(
					ex,
					"Lỗi cơ sở dữ liệu khi xem danh sách báo cáo chung cư {TenantId}.",
					tenantId);

				return ListTenantManagementReportResult.Failed(
					ListTenantManagementReportFailure.PersistenceFailure);
			}
		}

		public async Task<GetTenantManagementReportResult> GetAsync(
			Guid reportId, 
			CancellationToken cancellationToken)
		{
			CurrentIdentity identity;

			try
			{
				identity = currentIdentityContext.GetRequired();
			}
			catch(UnauthorizedAccessException ex)
			{
				logger.LogWarning(
					ex,
					"Không xác định được danh tính khi xem báo cáo {ReportId}.",
					reportId);

				return GetTenantManagementReportResult.Failed(
					GetTenantManagementReportFailure.InvalidIdentity);
			}

			if(identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is null)
			{
				return GetTenantManagementReportResult.Failed(
					GetTenantManagementReportFailure.InvalidIdentity);
			}

			var tenantId = identity.TenantId.Value;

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
				return GetTenantManagementReportResult.Failed(
					GetTenantManagementReportFailure.TenantNotOperational);
			}

			try
			{
				var report = await dbcontext.TenantManagementReports
					.AsNoTracking()
					.Include(x => x.Expenses)
					.SingleOrDefaultAsync(x =>
						x.Id == reportId &&
						x.TenantId == tenantId &&
						(
							x.Status != TenantManagementReportStatusEnum.Draft ||
							x.CreatedByManagerId == identity.UserId
						),
					cancellationToken);

				if(report is null)
				{
					return GetTenantManagementReportResult.Failed(
						GetTenantManagementReportFailure.ReportNotFound);
				}

				return GetTenantManagementReportResult.Success(
					ToResponse(report));
			}
			catch(DbException ex)
			{
				logger.LogError(
					ex,
					"Lỗi cơ sở dữ liệu khi xem báo cáo {ReportId}.",
					reportId);

				return GetTenantManagementReportResult.Failed(
					GetTenantManagementReportFailure.PersistenceFailure);
			}
		}

		public async Task<ApproveTenantManagementReportResult> ApproveAsync(
			Guid reportId, 
			CancellationToken cancellationToken = default)
		{
			CurrentIdentity identity;

			try
			{
				identity = currentIdentityContext.GetRequired();
			}
			catch(UnauthorizedAccessException ex)
			{
				logger.LogWarning(
					ex,
					"Không xác định được danh tính khi duyệt báo cao {ReportId}.",
					reportId);

				return ApproveTenantManagementReportResult.Failed(
					ApproveTenantManagementReportFailure.InvalidIdentity);
			}

			if(identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is null)
			{
				return ApproveTenantManagementReportResult.Failed(
					ApproveTenantManagementReportFailure.InvalidIdentity);
			}

			var tenantId = identity.TenantId.Value;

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
				return ApproveTenantManagementReportResult.Failed(
					ApproveTenantManagementReportFailure.TenantNotOperational);
			}

			var isTenantAdmin = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.Id == identity.UserId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active)
				.AnyAsync(x => dbcontext.UserRoles.Any(r =>
					r.UserId == x.Id &&
					r.TenantId == tenantId &&
					r.Scope == RoleScopeEnum.Tenant &&
					r.RevokedAt == null &&
					!r.Role.IsDeleted &&
					r.Role.Scope == RoleScopeEnum.Tenant &&
					r.Role.TenantId == tenantId &&
					r.Role.Code == DbInitializer.TenantAdminRoleCode),
				cancellationToken);

			if (!isTenantAdmin)
			{
				return ApproveTenantManagementReportResult.Failed(
					ApproveTenantManagementReportFailure.InvalidIdentity);
			}

			var report = await dbcontext.TenantManagementReports
				.SingleOrDefaultAsync(x =>
					x.Id == reportId &&
					x.TenantId == tenantId,
				cancellationToken);

			if(report is null)
			{
				return ApproveTenantManagementReportResult.Failed(
					ApproveTenantManagementReportFailure.ReportNotFound);
			}

			if(report.Status == TenantManagementReportStatusEnum.Approved)
			{
				return ApproveTenantManagementReportResult.Failed(
					ApproveTenantManagementReportFailure.ReportAlreadyApproved);
			}

			if(report.Status != TenantManagementReportStatusEnum.Submitted)
			{
				return ApproveTenantManagementReportResult.Failed(
					ApproveTenantManagementReportFailure.ReportNotSubmitted);
			}

			if(report.SubmittedByManagerId is null)
			{
				return ApproveTenantManagementReportResult.Failed(
					ApproveTenantManagementReportFailure.ManagerRecipientNotFound);
			}

			var managerExists = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == report.SubmittedByManagerId.Value &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
				cancellationToken);

			if (!managerExists)
			{
				return ApproveTenantManagementReportResult.Failed(
					ApproveTenantManagementReportFailure.ManagerRecipientNotFound);
			}

			var approvedAt = DateTimeOffset.UtcNow;

			await using var transaction =
				await dbcontext.Database.BeginTransactionAsync(cancellationToken);

			try
			{
				report.Status = TenantManagementReportStatusEnum.Approved;

				report.ApprovedByOwnerId = identity.UserId;

				report.ApprovedAt = approvedAt;

				report.UpdatedAt = approvedAt;

				var payload = JsonSerializer.SerializeToDocument(
					new
					{
						ReportId = report.Id,
						TenantId = tenantId,
						Year = report.Year,
						Quarter = report.Quarter,
						ApprovedByOwnerId = identity.UserId,
						ApprovedAt = approvedAt
					});

				notificationService.Add(
					new Notification
					{
						Id = Guid.NewGuid(),
						TenantId = tenantId,
						RecipientUserId = report.SubmittedByManagerId.Value,
						ActorUserId = identity.UserId,
						Scope = NotificationScope.Tenant,
						Type = NotificationTypes.ManagementReportApproved,
						Title = "Báo cáo đã được Chủ chung cư duyệt.",
						Body = $"Báo cáo kỳ {report.Quarter}/{report.Year} " +
								$"đã được Chủ chung cư duyệt.",
						PayloadJson = payload,
						ReferenceType = "tenant_management_report",
						ReferenceId = report.Id,
						IdempotencyKey = $"management-report:{report.Id}:" +
										$"approved:{report.SubmittedByManagerId.Value}",
						CreatedAt = approvedAt
					});

				await dbcontext.SaveChangesAsync(cancellationToken);

				await transaction.CommitAsync(cancellationToken);

				return ApproveTenantManagementReportResult.Success(
					new ApproveTenantManagementReportResponse(
						report.Id,
						report.TenantId,
						report.Year,
						report.Quarter,
						report.Status.ToString(),
						identity.UserId,
						approvedAt,
						true));
			}
			catch(DbUpdateConcurrencyException ex)
			{
				await transaction.RollbackAsync(cancellationToken);

				logger.LogWarning(
					ex,
					"Xung đột khi duyệt báo cáo {ReportId}.",
					reportId);

				return ApproveTenantManagementReportResult.Failed(
					ApproveTenantManagementReportFailure.ConcurrencyConflict);
			}
			catch(DbUpdateException ex)
			{
				await transaction.RollbackAsync(cancellationToken);

				logger.LogWarning(
					ex,
					"Không thể lưu trạng thái duyệt báo cáo {ReportId}.",
					reportId);

				return ApproveTenantManagementReportResult.Failed(
					ApproveTenantManagementReportFailure.PersistenceFailure);
			}
			catch(DbException ex)
			{
				logger.LogError(
					ex,
					"Lỗi cơ sở dữ liệu khi duyệt báo cáo {ReportId}.",
					reportId);

				return ApproveTenantManagementReportResult.Failed(
					ApproveTenantManagementReportFailure.PersistenceFailure);
			}
		}

		private async Task<StaffSnapshot> CalculateStaffAsync(
			Guid tenantId, 
			DateOnly from,
			DateOnly to, 
			CancellationToken cancellationToken)
		{
			var fromUtc = ToUtcStart(from);

			var toExclusiveUtc = ToUtcStart(to.AddDays(1));

			var managers = dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active &&
					x.UserRoles.Any(r =>
						r.TenantId == tenantId &&
						r.Scope == RoleScopeEnum.Tenant &&
						r.RevokedAt == null &&
						!r.Role.IsDeleted &&
						r.Role.Code == "MANAGER"));

			var staffs = dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active &&
					x.StaffStatus == StaffStatusEnum.Working &&
					x.UserRoles.Any(r =>
						r.TenantId == tenantId &&
						r.Scope == RoleScopeEnum.Tenant &&
						r.RevokedAt == null &&
						!r.Role.IsDeleted &&
						r.Role.Code == "STAFF"));

			var managerCount = await managers.CountAsync(cancellationToken);

			var staffCount = await staffs.CountAsync(cancellationToken);

			var newlyActivated = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active &&
					x.FirstPasswordSetAt >= fromUtc &&
					x.FirstPasswordSetAt < toExclusiveUtc &&
					x.UserRoles.Any(r =>
						r.TenantId == tenantId &&
						r.Scope == RoleScopeEnum.Tenant &&
						r.RevokedAt == null &&
						(r.Role.Code == "MANAGER" ||
						r.Role.Code == "STAFF")))
				.CountAsync(cancellationToken);

			var unknownEmploymentDate = await dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active &&
					x.FirstPasswordSetAt == null &&
					x.UserRoles.Any(r =>
						r.TenantId == tenantId &&
						r.Scope == RoleScopeEnum.Tenant &&
						r.RevokedAt == null &&
						(r.Role.Code == "MANAGER" ||
						r.Role.Code == "STAFF")))
				.CountAsync(cancellationToken);

			return new StaffSnapshot(
				managerCount + staffCount,
				managerCount,
				staffCount,
				newlyActivated,
				unknownEmploymentDate);
		}

		private async Task<FinancialSnapshot> CalculateFinancialAsync(
			Guid tenantId,
			DateOnly from,
			DateOnly to, 
			CancellationToken cancellationToken)
		{
			var fromUtc = ToUtcStart(from);

			var toExclusiveUtc = ToUtcStart(to.AddDays(1));

			var billed = await dbcontext.Invoices
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.BillingPeriod >= fromUtc &&
					x.BillingPeriod < toExclusiveUtc &&
					x.Status != TenantInvoiceStatus.Draft &&
					x.Status != TenantInvoiceStatus.Rejected)
				.SumAsync(x => (decimal?)x.TotalAmount, 
					cancellationToken);

			var collected = await dbcontext.InvoicePaymentAllocations
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					x.PaymentTransaction.OccurredAt >= fromUtc &&
					x.PaymentTransaction.OccurredAt < toExclusiveUtc &&
					x.PaymentTransaction.Status ==
						PaymentTransactionStatus.Verified)
				.SumAsync(x => (decimal?)x.AmountApplied,
					cancellationToken);

			var payroll = await dbcontext.Payrolls
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.PayrollMonth >= from &&
					x.PayrollMonth <= to &&
					x.Status == PayrollStatusEnum.Published)
				.SumAsync(x => (decimal?)x.Netpay,
					cancellationToken);

			decimal? outstanding =
				billed.HasValue && collected.HasValue
					? billed.Value - collected.Value
					: null;

			return new FinancialSnapshot(
				billed,
				collected,
				outstanding,
				payroll);
		}

		private async Task<PopulationSnapshot> CalculatePopulationAsync(
			Guid tenantId,
			DateOnly from,
			DateOnly to,
			DateTimeOffset asOf,
			CancellationToken cancellationToken)
		{
			var fromUtc = ToUtcStart(from);

			var toExclusiveUtc = ToUtcStart(to.AddDays(1));

			var residentAccounts = dbcontext.Users
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active &&
					x.UserRoles.Any(r =>
						r.TenantId == tenantId &&
						r.Scope == RoleScopeEnum.Tenant &&
						r.RevokedAt == null &&
						r.Role.Code == "RESIDENT"));

			var activeResidentAccountCount =
				await residentAccounts.CountAsync(cancellationToken);

			var newResidentAccountCount = await residentAccounts
				.Where(x =>
					x.FirstPasswordSetAt >= fromUtc &&
					x.FirstPasswordSetAt < toExclusiveUtc)
				.CountAsync(cancellationToken);

			var activeContracts = dbcontext.Contracts
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.ResidentId != null &&
					x.StartsAt <= asOf &&
					x.EndsAt >= asOf);

			var activeContractCount =
				await activeContracts.CountAsync(cancellationToken);

			var newContractCount = await dbcontext.Contracts
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					x.ResidentId != null &&
					!x.IsDeleted &&
					x.StartsAt >= fromUtc &&
					x.StartsAt < toExclusiveUtc)
				.CountAsync(cancellationToken);

			var endedContractCount = await dbcontext.Contracts
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.ResidentId != null &&
					x.EndsAt >= fromUtc &&
					x.EndsAt < toExclusiveUtc)
				.CountAsync(cancellationToken);

			var occupiedApartmentIds = await dbcontext.Apartments
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					(x.OccupancyStatus == ApartmentOccupancyStatusEnum.Contracted ||
					 x.OccupancyStatus == ApartmentOccupancyStatusEnum.ResidentAssigned))
				.Select(x => x.Id)
				.ToListAsync(cancellationToken);

			var history = await dbcontext.ApartmentPopulationHistories
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					x.EffectiveAt <= asOf)
				.OrderByDescending(x => x.EffectiveAt)
				.ThenByDescending(x => x.CreatedAt)
				.ToListAsync(cancellationToken);

			var latestByApartment = history
				.GroupBy(x => x.ApartmentId)
				.ToDictionary(
					x => x.Key,
					x => x.First());

			var populationComplete = occupiedApartmentIds
				.All(x => latestByApartment.ContainsKey(x));

			int? actualResidentCount = null;

			if (populationComplete)
			{
				actualResidentCount = occupiedApartmentIds.Sum(
					x => latestByApartment[x].PopulationCount);
			}

			var historyChangeCount = await dbcontext.ApartmentPopulationHistories
				.AsNoTracking()
				.Where(x =>
					x.TenantId == tenantId &&
					x.EffectiveAt >= fromUtc &&
					x.EffectiveAt < toExclusiveUtc)
				.CountAsync(cancellationToken);

			return new PopulationSnapshot(
				activeResidentAccountCount,
				activeContractCount,
				occupiedApartmentIds.Count,
				actualResidentCount,
				newResidentAccountCount,
				newContractCount,
				endedContractCount,
				historyChangeCount,
				populationComplete);
		}

		private static DateTimeOffset ToUtcStart(DateOnly date)
		{
			return new DateTimeOffset(
				date.ToDateTime(TimeOnly.MinValue),
					TimeSpan.Zero);
		}

		private string? BuildMissingDataNote(
			TenantManagementReport report)
		{
			var missing = new List<string>();

			if(!report.ResignedStaffCount.HasValue &&
				!report.ManualResignedStaffCount.HasValue)
			{
				missing.Add("Số nhân sự nghỉ việc");
			}

			if(!report.ActualResidentCount.HasValue &&
				!report.ManualActualResidentCount.HasValue)
			{
				missing.Add("Số người thực tế trong căn hộ");
			}

			if (!report.IsFinanceDataComplete)
			{
				missing.Add("Dữ liệu tài chính");
			}

			return missing.Count == 0
				? null
				: string.Join("; ", missing);
		}

		private static bool IsPartial(
			ReportSummaryRow report)
		{
			return 
				!report.IsFinanceDataComplete ||
				!report.IsPopulationDataComplete ||

				(!report.ResignedStaffCount.HasValue &&
				!report.ManualResignedStaffCount.HasValue) ||

				(!report.ActualResidentCount.HasValue &&
				!report.ManualActualResidentCount.HasValue);
		}

		private static TenantManagementReportResponse ToResponse(
			TenantManagementReport report)
		{
			return new TenantManagementReportResponse(
				report.Id,
				report.TenantId,
				report.Year,
				report.Quarter,
				report.PeriodFrom,
				report.PeriodTo,
				report.AsOf,
				report.Status.ToString(),

				new StaffReportSection(
					report.WorkingStaffCount,
					report.ManagerCount,
					report.StaffCount,
					report.NewlyActivatedStaffCount,
					report.ManualResignedStaffCount ?? report.ResignedStaffCount,
					report.UnknownEmploymentDateCount),

				new FinancialReportSection(
					report.BilledAmount,
					report.CollectedAmount,
					report.OutstandingAmount,
					report.PayrollExpenseAmount,
					report.ManualExpenseAmount,
					report.ProfitAmount,
					report.IsFinanceDataComplete),

				new PopulationReportSection(
					report.ActiveResidentAccountCount,
					report.ActiveResidentContractCount,
					report.OccupiedApartmentCount,
					report.ManualActualResidentCount ?? report.ActualResidentCount,
					report.NewResidentAccountCount,
					report.NewContractCount,
					report.EndedContractCount,
					report.PopulationHistoryChangeCount,
					report.IsPopulationDataComplete),

				report.MissingDataNote,

				report.Expenses.Select(x => new ManualReportExpenseResponse(
					x.Id,
					x.Category,
					x.Amount,
					x.OccurredOn,
					x.Description))
				.ToArray(),

				report.CreatedAt,
				report.UpdatedAt,
				report.SubmittedAt);
		}

		private sealed record ReportSummaryRow(
			Guid Id,
			int Year,
			int Quarter,
			DateOnly PeriodFrom,
			DateOnly PeriodTo,
			TenantManagementReportStatusEnum Status,
			DateTimeOffset AsOf,
			DateTimeOffset? SubmittedAt,
			decimal? CollectedAmount,
			decimal? ProfitAmount,
			int WorkingStaffCount,
			int ActiveResidentAccountCount,
			bool IsFinanceDataComplete,
			bool IsPopulationDataComplete,
			int? ResignedStaffCount,
			int? ManualResignedStaffCount,
			int? ActualResidentCount,
			int? ManualActualResidentCount,
			string? MissingDataNote);

		private sealed record StaffSnapshot(
			int WorkingStaffCount,
			int ManagerCount,
			int StaffCount,
			int NewlyActivatedStaffCount,
			int UnknownEmploymentDateCount);

		private sealed record FinancialSnapshot(
			decimal? BilledAmount,
			decimal? CollectedAmount,
			decimal? OutstandingAmount,
			decimal? PayrollExpenseAmount);

		private sealed record PopulationSnapshot(
			int ActiveResidentAccountCount,
			int ActiveResidentContractCount,
			int OccupiedApartmentCount,
			int? ActualResidentCount,
			int NewResidentAccountCount,
			int NewContractCount,
			int EndedContractCount,
			int PopulationHistoryChangeCount,
			bool IsPopulationDataComplete);
	}
}
