using EzCondo.BackEndServer.Contracts.Staffs;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.Staff
{
	public sealed class StaffDetailService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor)
		: IStaffDetailService
	{
		public async Task<StaffDetailResult> GetDetailAsync(
			Guid staffId, 
			GetStaffDetailRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			const int maxPageNumber = 100_000;
			const int maxPageSize= 100;

			if(staffId == Guid.Empty ||
				request.PayrollPageNumber < 1 ||
				request.PayrollPageNumber > maxPageNumber ||
				request.PayrollPageSize < 1 ||
				request.PayrollPageSize > maxPageSize)
			{
				return StaffDetailResult.Failed(
					StaffDetailFailure.InvalidRequest);
			}

			if(!TryGetTenantIdentity(
				out var currentUserId,
				out var tenantId))
			{
				return StaffDetailResult.Failed(
					StaffDetailFailure.InvalidIdentity);
			}

			var currentUserIsActive = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == currentUserId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active,
				cancellationToken);

			if (!currentUserIsActive)
			{
				return StaffDetailResult.Failed(
					StaffDetailFailure.InvalidIdentity);
			}

			var tenantIsOperational = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == tenantId &&
					(
						x.Status == TenantStatusEnum.Trial ||
						x.Status == TenantStatusEnum.Active
					),
				cancellationToken);

			if (!tenantIsOperational)
			{
				return StaffDetailResult.Failed(
					StaffDetailFailure.TenantNotOperational);
			}

			var staff =
				await (
					from user in dbcontext.Users.AsNoTracking()

					where user.Id == staffId &&
					user.TenantId == tenantId &&
					!user.IsDeleted &&
					user.Status != UserStatusEnum.Inviting &&

					dbcontext.UserRoles
						.Any(userRole =>
							userRole.UserId == user.Id &&
							userRole.TenantId == tenantId &&
							userRole.Scope == RoleScopeEnum.Tenant &&
							userRole.RevokedAt == null &&
							userRole.Role.Scope == RoleScopeEnum.Tenant &&
							userRole.Role.TenantId == tenantId &&
							userRole.Role.Code == DbInitializer.StaffRoleCode &&
							!userRole.Role.IsDeleted)

					select new
					{
						user.Id,
						user.FullName,
						user.AvatarUrl,
						user.Email,
						user.PhoneNumber,
						user.DateOfBirth,
						user.CitizenId,
						user.EmployeementContract,
						user.BankName,
						user.BankAccountNumber,
						user.EmailConfirmed,
						user.Status,
						user.StaffStatus,
						user.FirstPasswordSetAt,
						user.CreatedAt,
						user.UpdatedAt
					})
					.FirstOrDefaultAsync(cancellationToken);

			if(staff is null)
			{
				return StaffDetailResult.Failed(
					StaffDetailFailure.StaffNotFound);
			}

			var payrollQuery =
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
				detail.StaffReceive == staff.Id &&
				payroll.TenantId == tenantId &&
				!payroll.IsDeleted

				select new
				{
					PayrollId = payroll.Id,
					payroll.Title,
					payroll.Version,
					payroll.Status,
					detail.BaseSalary,
					detail.Allowance,
					detail.Deduction,
					payroll.CreatedAt,
					payroll.PublishedAt
				};

			var totalCount = await payrollQuery.CountAsync(cancellationToken);

			var totalPages =
				totalCount == 0
					? 0
					: (int)Math.Ceiling(totalCount / (double)request.PayrollPageSize);

			var skipLong =
	((long)request.PayrollPageNumber - 1L)
	* request.PayrollPageSize;

			if (skipLong > int.MaxValue)
			{
				return StaffDetailResult.Failed(
					StaffDetailFailure.InvalidRequest);
			}

			var payrollRows =
				await payrollQuery
					.OrderByDescending(x => x.CreatedAt)
					.ThenByDescending(x => x.PayrollId)
					.Skip((int)skipLong)
					.Take(request.PayrollPageSize)
					.ToListAsync(cancellationToken);

			var payrollItems =
				payrollRows
					.Select(x =>
					{
						var netAmount =
							x.BaseSalary +
							x.Allowance -
							x.Deduction;

						return new StaffPayrollItemResponse(
							x.PayrollId,
							x.Title,
							x.Version,
							x.Status,
							x.BaseSalary,
							x.Allowance,
							x.Deduction,
							netAmount,
							x.CreatedAt,
							x.PublishedAt);
					})
					.ToList();

			var payrollResponse = new StaffPayrollPageResponse(
				request.PayrollPageNumber,
				request.PayrollPageSize,
				totalCount,
				totalPages,
				payrollItems);

			var response = new StaffDetailResponse(
				staff.Id,
				staff.FullName,
				staff.AvatarUrl,
				staff.Email,
				staff.PhoneNumber,
				staff.DateOfBirth,
				MaskCitizenId(staff.CitizenId),
				staff.EmployeementContract,
				staff.BankName,
				MaskBankAccount(staff.BankAccountNumber),
				staff.EmailConfirmed,
				staff.Status,
				staff.StaffStatus,
				staff.FirstPasswordSetAt,
				staff.CreatedAt,
				staff.UpdatedAt,
				payrollResponse);

			return StaffDetailResult.Success(response);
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

		private static string? MaskBankAccount(string? bankAccountNumber)
		{
			if (string.IsNullOrWhiteSpace(bankAccountNumber))
			{
				return null;
			}

			if(bankAccountNumber.Length <= 4){
				return new string('*', bankAccountNumber.Length);
			}

			return new string(
				'*',
				bankAccountNumber.Length - 4)
				+ bankAccountNumber[^4..];
		}

		private static string? MaskCitizenId(string? citizenId)
		{
			if (string.IsNullOrWhiteSpace(citizenId))
			{
				return null;
			}

			if(citizenId.Length <= 4)
			{
				return new string('*', citizenId.Length);
			}

			return new string(
				'*',
				citizenId.Length - 4)
				+ citizenId[^4..];
		}
	}
}
