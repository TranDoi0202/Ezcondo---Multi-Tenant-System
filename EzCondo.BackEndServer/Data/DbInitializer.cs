using Microsoft.EntityFrameworkCore;

using EzCondo.BackEndServer.Data.Entities.SchemaSecurity;
using EzCondo.BackEndServer.Data.Enums;

namespace EzCondo.BackEndServer.Data
{
	public sealed class DbInitializer
	{
		public const string PlatformAdminRoleCode = "PLATFORM_ADMIN";
		public const string TenantAdminRoleCode = "TENANT_ADMIN";
		public const string ManagerRoleCode = "MANAGER";
		public const string StaffRoleCode = "STAFF";
		public const string ResidentRoleCode = "RESIDENT";

		private const string InviteManagersPermissionCode =
			"tenant.managers.invite";
		private const string ReadManagerPermissionCode =
			"tenant.managers.read";
		private const string RevokeManagerInvitationPermissionCode =
			"tenant.managers.revoke_invitation";
		private const string InviteStaffPermissionCode =
			"tenant.staff.invite";
		private const string RevokeStaffInvitationPermissionCode =
			"tenant.staff.revoke_invitation";
		private const string InviteResidentsPermissionCode =
			"tenant.residents.invite";
		private const string RevokeResidentInvitationPermissionCode =
			"tenant.residents.revoke_invitation";

		private const long SeederAdvisoryLockId = 7_398_260_110_100_001;

		private readonly ApplicationDbContext _context;
		private readonly ILogger<DbInitializer> _logger;

		public DbInitializer(ApplicationDbContext context, ILogger<DbInitializer> logger)
		{
			_context = context;
			_logger = logger;
		}

		public async Task InitializeAsync(CancellationToken cancellationToken = default)
		{
			await _context.Database.MigrateAsync(cancellationToken);
			await SeedAsync(cancellationToken);
		}

		public async Task SeedAsync(CancellationToken cancellationToken = default)
		{
			ValidateSeedDefinitions();

			await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

			await AcquireSeederLockAsync(cancellationToken);
			await UpsertPlatformPermissionAsync(cancellationToken);
			await UpsertTenantPermissionAsync(cancellationToken);
			await SeedPlatformAdminRoleAsync(cancellationToken);

			var tenantIds = await _context.Tenants
				.AsNoTracking()
				.Select(x => x.Id)
				.ToListAsync(cancellationToken);

			foreach(var tenantId in tenantIds)
			{
				await SeedTenantRolesCoreAsync(tenantId, cancellationToken);
			}

			await _context.SaveChangesAsync(cancellationToken);
			await transaction.CommitAsync(cancellationToken);

			_logger.LogInformation(
				"Database reference data was initialized for {TenantCount} tenant(s).",
				tenantIds.Count);
		}

		public async Task SeedTenantDefaultsAsync(Guid tenantId, CancellationToken cancellationToken = default)
		{
			await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

			await SeedTenantDefaultCurrentTransactionAsync(
				tenantId,
				cancellationToken);
			await transaction.CommitAsync(cancellationToken);

			_logger.LogInformation(
				"Default roles were initialized for tenant {tenantId}.",
				tenantId);
		}

		public async Task SeedTenantDefaultCurrentTransactionAsync(
			Guid tenantId,
			CancellationToken cancellationToken = default)
		{
			if(_context.Database.CurrentTransaction is null)
			{
				throw new InvalidOperationException(
					"An active database transaction is required to seed tenant defaults.");
			}

			ValidateSeedDefinitions();
			await AcquireSeederLockAsync(cancellationToken);

			var tenantExists = await _context.Tenants
				.AnyAsync(x => x.Id == tenantId, cancellationToken);

			if(!tenantExists)
			{
				throw new InvalidOperationException(
					$"Cannot seed default roles because tenant '{tenantId}' does not exist.");
			}

			await UpsertTenantPermissionAsync(cancellationToken);
			await SeedTenantRolesCoreAsync(tenantId, cancellationToken);
			await _context.SaveChangesAsync(cancellationToken);
		}

		private async Task UpsertPlatformPermissionAsync(CancellationToken cancellationToken)
		{
			var existingPermissions = await _context.Permissions
				.Where(x => x.Scope == RoleScopeEnum.Platform)
				.ToDictionaryAsync(x => x.Code, cancellationToken);

			foreach(var seed in PlatformPermissionSeeds)
			{
				if(existingPermissions.TryGetValue(seed.Code, out var permission))
				{
					permission.Description = seed.Description;
					continue;
				}

				_context.Permissions.Add(new Permission
				{
					Scope = RoleScopeEnum.Platform,
					Code = seed.Code,
					Description = seed.Description
				});
			}
		}

		private async Task UpsertTenantPermissionAsync(CancellationToken cancellationToken)
		{
			var existingPermissions = await _context.Permissions
				.Where(x => x.Scope == RoleScopeEnum.Tenant)
				.ToDictionaryAsync(x => x.Code, cancellationToken);

			foreach(var seed in TenantPermissionSeeds)
			{
				if(existingPermissions.TryGetValue(seed.Code, out var permission))
				{
					permission.Description = seed.Description;
					continue;
				}

				_context.Permissions.Add(new Permission
				{
					Scope = RoleScopeEnum.Tenant,
					Code = seed.Code,
					Description = seed.Description
				});
			}
		}

		private async Task SeedPlatformAdminRoleAsync(CancellationToken cancellationToken)
		{
			var role = await _context.Roles
				.OrderBy(x => x.IsDeleted)
				.FirstOrDefaultAsync(
				x => x.Scope == RoleScopeEnum.Platform &&
					x.TenantId == null &&
					x.Code == PlatformAdminRoleCode,
				cancellationToken);

			if(role is null)
			{
				role = new Role
				{
					Id = Guid.NewGuid(),
					Scope = RoleScopeEnum.Platform,
					TenantId = null,
					Code = PlatformAdminRoleCode,
					Name = "Quản trị viên nền tảng",
					IsSystem = true,
					IsDeleted = false
				};

				_context.Roles.Add(role);
			}
			else
			{
				role.Name = "Quản trị viên nền tảng";
				role.IsSystem = true;
				role.IsDeleted = false;
			}

			var assignedPermissions = await _context.RolePermissions
				.Where(x => x.Scope == RoleScopeEnum.Platform && x.RoleId == role.Id)
				.ToListAsync(cancellationToken);

			var assignedPermissionCodes = assignedPermissions
				.Select(x => x.PermissionCode)
				.ToHashSet(StringComparer.Ordinal);
			var expectedPermissionCodes = PlatformPermissionSeeds
				.Select(x => x.Code)
				.ToHashSet(StringComparer.Ordinal);

			_context.RolePermissions.RemoveRange(
				assignedPermissions.Where(x => !expectedPermissionCodes.Contains(x.PermissionCode)));

			foreach(var permission in PlatformPermissionSeeds)
			{
				if (!assignedPermissionCodes.Contains(permission.Code))
				{
					_context.RolePermissions.Add(new RolePermission
					{
						Scope = RoleScopeEnum.Platform,
						RoleId = role.Id,
						PermissionCode = permission.Code
					});
				}
			}
		}

		private async Task SeedTenantRolesCoreAsync(Guid tenantId, CancellationToken cancellationToken)
		{
			var existingRoles = await _context.Roles
				.Where(x => x.Scope == RoleScopeEnum.Tenant && x.TenantId == tenantId)
				.ToDictionaryAsync(x => x.Code, cancellationToken);

			foreach(var roleSeed in TenantRoleSeeds)
			{
				Role role;

				if (existingRoles.TryGetValue(roleSeed.Code, out var existingRole))
				{
					role = existingRole;
					role.Name = roleSeed.Name;
					role.IsSystem = true;
					role.IsDeleted = false;
				}
				else
				{
					role = new Role
					{
						Id = Guid.NewGuid(),
						Scope = RoleScopeEnum.Tenant,
						TenantId = tenantId,
						Code = roleSeed.Code,
						Name = roleSeed.Name,
						IsSystem = true,
						IsDeleted = false
					};

					_context.Roles.Add(role);
				}

				var assignedPermissionCodes = (await _context.RolePermissions
					.Where(x =>
						x.Scope == RoleScopeEnum.Tenant &&
						x.RoleId == role.Id)
					.Select(x => x.PermissionCode)
					.ToListAsync(cancellationToken))
					.ToHashSet(StringComparer.Ordinal);

				foreach(var permissionCode in roleSeed.PermissionCodes)
				{
					if (!assignedPermissionCodes.Contains(permissionCode))
					{
						_context.RolePermissions.Add(new RolePermission
						{
							Scope = RoleScopeEnum.Tenant,
							RoleId = role.Id,
							PermissionCode = permissionCode
						});
					}
				}
			}
		}

		private async Task AcquireSeederLockAsync(CancellationToken cancellationToken)
		{
			if(_context.Database.ProviderName != "Npgsql.EntityFrameworkCore.PostgreSQL")
			{
				return;
			}

			await _context.Database.ExecuteSqlRawAsync(
				$"SELECT pg_advisory_xact_lock({SeederAdvisoryLockId})",
				cancellationToken);
		}

		private static void ValidateSeedDefinitions()
		{
			EnsureUniqueCodes(PlatformPermissionSeeds.Select(x => x.Code), "Platform permission");
			EnsureUniqueCodes(TenantPermissionSeeds.Select(x => x.Code), "Tenant permission");
			EnsureUniqueCodes(TenantRoleSeeds.Select(x => x.Code), "Tenant role");
			ValidateTenantInvitationPermissionMatrix();

			var tenantPermissionCodes = TenantPermissionSeeds
				.Select(x => x.Code)
				.ToHashSet(StringComparer.Ordinal);

			foreach(var role in TenantRoleSeeds)
			{
				var duplicatePermissionCodes = role.PermissionCodes
					.GroupBy(
						x => x,
						StringComparer.Ordinal)
					.Where(x => x.Count() > 1)
					.Select(x => x.Key)
					.ToArray();

				if (duplicatePermissionCodes.Length > 0)
				{
					throw new InvalidOperationException(
						$"Role '{role.Code}' chứa permission bị lặp: " +
						string.Join(", ", duplicatePermissionCodes));
				}

				var unknownCodes = role.PermissionCodes
					.Where(x => !tenantPermissionCodes.Contains(x))
					.ToArray();

				if(unknownCodes.Length > 0)
				{
					throw new InvalidOperationException(
						$"Role '{role.Code}' contains unknown permission codes: " +
						string.Join(", ", unknownCodes));
				}
			}
		}

		private static void ValidateTenantInvitationPermissionMatrix()
		{
			var invitationPermissionCodes = new HashSet<string>(
				[
					InviteManagersPermissionCode,
					RevokeManagerInvitationPermissionCode,
					InviteStaffPermissionCode,
					RevokeStaffInvitationPermissionCode,
					InviteResidentsPermissionCode,
					RevokeResidentInvitationPermissionCode
				],
				StringComparer.Ordinal);

			foreach (var role in TenantRoleSeeds)
			{
				IReadOnlyCollection<string>? expectedPermissionCodes =
					role.Code switch
					{
						TenantAdminRoleCode =>
						[
							InviteManagersPermissionCode,
							RevokeManagerInvitationPermissionCode
						],

						ManagerRoleCode =>
						[
							InviteStaffPermissionCode,
							RevokeStaffInvitationPermissionCode
						],

						StaffRoleCode =>
						[
							InviteResidentsPermissionCode,
							RevokeResidentInvitationPermissionCode
						],

						ResidentRoleCode => [],
						_ => null
					};

				if (expectedPermissionCodes is null)
				{
					continue;
				}

				var actualPermissionCodes = role.PermissionCodes
					.Where(invitationPermissionCodes.Contains)
					.ToHashSet(StringComparer.Ordinal);

				if (!actualPermissionCodes.SetEquals(expectedPermissionCodes))
				{
					throw new InvalidOperationException(
						$"Role '{role.Code}' có ma trận permission lời mời không hợp lệ. " +
						$"Mong đợi: {string.Join(", ", expectedPermissionCodes)}. " +
						$"Thực tế: {string.Join(", ", actualPermissionCodes)}.");
				}
			}
		}

		private static void EnsureUniqueCodes(IEnumerable<string> codes, string definitionName)
		{
			var duplicateCodes = codes
				.GroupBy(x => x, StringComparer.Ordinal)
				.Where(x => x.Count() > 1)
				.Select(x => x.Key)
				.ToArray();

			if(duplicateCodes.Length > 0)
			{
				throw new InvalidOperationException(
					$"{definitionName} seed contains duplicate codes: " +
					string.Join(", ", duplicateCodes));
			}
		}

		private sealed record PermissionSeed(string Code, string Description);

		private sealed record TenantRoleSeed(
			string Code,
			string Name,
			IReadOnlyCollection<string> PermissionCodes);

		private static readonly PermissionSeed[] PlatformPermissionSeeds =
		{
			new("platform.tenants.read", "Xem danh sách và chi tiết tenant"),
			new("platform.tenants.create", "Tạo tenant"),
			new("platform.tenants.update", "Cập nhật thông tin tenant"),
			new("platform.tenants.change_status", "Thay đổi trạng thái tenant"),
			new("platform.tenant_invitations.read", "Xem lời mời chủ chung cư"),
			new("platform.tenant_invitations.create", "Tạo lời mời chủ chung cư"),
			new("platform.tenant_invitations.revoke", "Thu hồi lời mời chủ chung cư"),
			new("platform.subscription_plans.read", "Xem gói thuê bao"),
			new("platform.subscription_plans.create", "Tạo gói thuê bao"),
			new("platform.subscription_plans.update", "Cập nhật gói thuê bao"),
			new("platform.subscription_plans.retire", "Ngừng cung cấp gói thuê bao"),
			new("platform.subscriptions.read", "Xem thuê bao của tenant"),
			new("platform.subscriptions.create", "Tạo thuê bao cho tenant"),
			new("platform.subscriptions.update", "Cập nhật thuê bao"),
			new("platform.subscriptions.cancel", "Hủy thuê bao"),
			new("platform.subscriptions.notify_renewal", "Gửi thông báo gia hạn thuê bao"),
			new("platform.subscription_invoices.read", "Xem hóa đơn thuê bao"),
			new("platform.subscription_invoices.create", "Tạo hóa đơn thuê bao"),
			new("platform.subscription_invoices.issue", "Phát hành hóa đơn thuê bao"),
			new("platform.subscription_invoices.cancel", "Hủy hóa đơn thuê bao"),
			new("platform.subscription_payments.read", "Xem thanh toán thuê bao"),
			new("platform.subscription_payments.reconcile", "Đối soát thanh toán thuê bao"),
			new("platform.subscription_payments.refund", "Hoàn tiền thanh toán thuê bao"),
			new("platform.subscription_payments.cancel", "Hủy lệnh thanh toán thuê bao"),
			new("platform.support_tickets.read", "Xem yêu cầu hỗ trợ"),
			new("platform.support_tickets.assign", "Phân công yêu cầu hỗ trợ"),
			new("platform.support_tickets.update", "Cập nhật yêu cầu hỗ trợ"),
			new("platform.support_tickets.resolve", "Hoàn tất yêu cầu hỗ trợ"),
			new("platform.incidents.read", "Xem sự cố hệ thống"),
			new("platform.incidents.create", "Ghi nhận sự cố hệ thống"),
			new("platform.incidents.assign", "Phân công xử lý sự cố hệ thống"),
			new("platform.incidents.update", "Cập nhật sự cố hệ thống"),
			new("platform.incidents.resolve", "Kết thúc sự cố hệ thống"),
			new("platform.incidents.notify", "Gửi thông báo sự cố cho tenant bị ảnh hưởng"),
			new("platform.monitoring.read", "Xem giám sát vận hành nền tảng"),
			new("platform.reports.read", "Xem báo cáo nền tảng"),
			new("platform.reports.export", "Xuất báo cáo nền tảng"),
			new("platform.users.read", "Xem người dùng nền tảng"),
			new("platform.users.invite", "Mời người dùng nền tảng"),
			new("platform.users.assign_role", "Gán vai trò nền tảng")
		};

		private static readonly PermissionSeed[] TenantPermissionSeeds =
		{
			new("tenant.settings.read", "Xem cấu hình tenant"),
			new("tenant.settings.update", "Cập nhật cấu hình tenant"),
			new("tenant.roles.read", "Xem vai trò tenant"),
			new("tenant.roles.create", "Tạo vai trò tenant"),
			new("tenant.roles.update", "Cập nhật vai trò tenant"),
			new("tenant.roles.delete", "Xóa vai trò tenant"),
			new("tenant.roles.assign", "Gán vai trò tenant cho người dùng"),
			new("tenant.staff.read", "Xem nhân viên"),
			new("tenant.staff.create", "Tạo hồ sơ nhân viên"),
			new("tenant.staff.update", "Cập nhật hồ sơ nhân viên"),
			new(InviteStaffPermissionCode, "Mời nhân viên tham gia tenant"),
			new(RevokeStaffInvitationPermissionCode, "Thu hồi lời mời nhân viên"),
			new("tenant.staff.assign_role", "Thay đổi vai trò nhân viên"),
			new("tenant.attendance.qr.create", "Sinh mã QR chấm công"),
			new("tenant.attendance.check_in", "Quét mã QR chấm công"),
			new("tenant.apartments.read", "Xem căn hộ trong tenant"),
			new("tenant.apartments.create", "Tạo căn hộ"),
			new("tenant.apartments.update", "Cập nhật căn hộ"),
			new("tenant.apartments.update_status", "Cập nhật trạng thái căn hộ"),
			new("tenant.apartments.read_own", "Xem căn hộ của bản thân"),
			new("tenant.residents.read", "Xem cư dân"),
			new(
				"tenant.tenant_info.read",
				"Xem thông tin chung cư"),
			new(
				"tenant.operations_dashboard.read",
				"Xem Dashboard tổng quan vận hành"),
			new(
				"tenant.notifications.read",
				"Xem thông báo trong tenant"),
			new(
				"tenant.reports.read",
				"Xem báo cáo vận hành chung cư"),
			new(
				InviteManagersPermissionCode,
				"Mời quản lý tham gia tenant"),
			new(
				ReadManagerPermissionCode,
				"Xem thông tin quản lý"),
			new(
				RevokeManagerInvitationPermissionCode,
				"Thu hồi lời mời quản lý"),
			new(
				"tenant.reports.submit",
				"Gửi báo cáo vận hành cho Chủ chung cư"),
			new(
				"tenant.reports.approve",
				"Phê duyệt báo cáo vận hành chung cư"),
			new("tenant.reports.update", "Cập nhật báo cáo vận hành chung cư"),
			new("tenant.residents.create", "Tạo hồ sơ cư dân"),
			new("tenant.residents.update", "Cập nhật hồ sơ cư dân"),
			new("tenant.reports.create", "Tạo báo cáo"),
			new(RevokeResidentInvitationPermissionCode, "Thu hồi lời mời cư dân"),
			new(InviteResidentsPermissionCode, "Mời cư dân tham gia tenant"),
			new("tenant.contracts.read", "Xem hợp đồng căn hộ"),
			new("tenant.contracts.create", "Tạo hợp đồng căn hộ"),
			new("tenant.contracts.update", "Cập nhật hợp đồng căn hộ"),
			new("tenant.contracts.import", "Nhập hợp đồng căn hộ"),
			new("tenant.contracts.renew", "Gia hạn hợp đồng căn hộ"),
			new("tenant.contracts.read_own", "Xem hợp đồng của bản thân"),
			new("tenant.services.read", "Xem dịch vụ tenant"),
			new("tenant.services.create", "Tạo dịch vụ tenant"),
			new("tenant.services.update", "Cập nhật dịch vụ tenant"),
			new("tenant.services.change_status", "Thay đổi trạng thái dịch vụ tenant"),
			new("tenant.billing_periods.read", "Xem kỳ tính phí"),
			new("tenant.billing_periods.create", "Tạo kỳ tính phí"),
			new("tenant.billing_periods.update", "Cập nhật kỳ tính phí"),
			new("tenant.billing_periods.issue", "Phát hành kỳ tính phí"),
			new("tenant.billing_periods.close", "Đóng kỳ tính phí"),
			new("tenant.invoices.read", "Xem hóa đơn tenant"),
			new("tenant.invoices.create", "Tạo hóa đơn tenant"),
			new("tenant.invoices.update", "Cập nhật hóa đơn tenant"),
			new("tenant.invoices.issue", "Phát hành hóa đơn tenant"),
			new("tenant.invoices.cancel", "Hủy hóa đơn tenant"),
			new("tenant.invoices.send", "Gửi hóa đơn cho cư dân"),
			new("tenant.invoices.read_own", "Xem hóa đơn của bản thân"),
			new("tenant.payments.read", "Xem thanh toán tenant"),
			new("tenant.payments.create", "Tạo lệnh thanh toán tenant"),
			new("tenant.payments.reconcile", "Đối soát thanh toán tenant"),
			new("tenant.payments.pay_own", "Thanh toán nghĩa vụ của bản thân"),
			new("tenant.payroll_batches.read", "Xem bảng lương"),
			new("tenant.payroll_batches.create", "Lập bảng lương nháp"),
			new("tenant.payroll_batches.update", "Cập nhật bảng lương nháp"),
			new("tenant.payroll_batches.submit", "Trình duyệt bảng lương"),
			new("tenant.payroll_batches.approve", "Duyệt bảng lương"),
			new("tenant.payroll_batches.reject", "Từ chối bảng lương"),
			new("tenant.payroll_batches.issue", "Phát hành bảng lương đã duyệt"),
			new("tenant.payroll_entries.read_own", "Xem mục lương của bản thân"),
			new("tenant.payroll_entries.confirm_own", "Xác nhận bảng lương của bản thân"),
			new("tenant.refunds.read", "Xem yêu cầu hoàn tiền"),
			new("tenant.refunds.create", "Lập yêu cầu hoàn tiền nháp"),
			new("tenant.refunds.update", "Cập nhật yêu cầu hoàn tiền nháp"),
			new("tenant.refunds.submit", "Trình duyệt yêu cầu hoàn tiền"),
			new("tenant.refunds.approve", "Duyệt yêu cầu hoàn tiền"),
			new("tenant.refunds.reject", "Từ chối yêu cầu hoàn tiền"),
			new("tenant.refunds.issue", "Thực hiện hoàn tiền đã duyệt"),
			new("tenant.complaints.read", "Xem khiếu nại trong tenant"),
			new("tenant.complaints.create", "Tạo khiếu nại"),
			new("tenant.complaints.read_own", "Xem khiếu nại của bản thân"),
			new("tenant.complaints.assign", "Phân công xử lý khiếu nại"),
			new("tenant.complaints.update", "Cập nhật quá trình xử lý khiếu nại"),
			new("tenant.complaints.resolve", "Hoàn tất xử lý khiếu nại"),
			new("tenant.documents.read", "Xem tài liệu tenant"),
			new("tenant.documents.create", "Tạo tài liệu tenant"),
			new("tenant.documents.update", "Cập nhật tài liệu tenant"),
			new("tenant.documents.publish", "Công bố tài liệu tenant"),
			new("tenant.documents.archive", "Lưu trữ tài liệu tenant"),
			new("tenant.reports.financial", "Xem báo cáo tài chính"),
			new("tenant.reports.profit", "Xem báo cáo lợi nhuận"),
			new("tenant.reports.staff", "Xem báo cáo nhân sự"),
			new("tenant.reports.population", "Xem báo cáo cư dân"),
			new("tenant.reports.infrastructure", "Xem báo cáo cơ sở vật chất"),
			new("tenant.profile.read_own", "Xem hồ sơ của bản thân"),
			new("tenant.ai.use", "Sử dụng trợ lý AI trong phạm vi tenant")
		};

		private static readonly TenantRoleSeed[] TenantRoleSeeds =
		{
			new(
				TenantAdminRoleCode,
				"Chủ chung cư",
				new[]
				{
					"tenant.settings.read", "tenant.settings.update",
					"tenant.roles.read", "tenant.roles.create", "tenant.roles.update",
					"tenant.roles.delete", "tenant.roles.assign", "tenant.operations_dashboard.read",
					InviteManagersPermissionCode,
					ReadManagerPermissionCode,
					RevokeManagerInvitationPermissionCode,
					"tenant.staff.read", "tenant.notifications.read",
					"tenant.staff.update", "tenant.reports.read", "tenant.reports.approve",
					"tenant.staff.assign_role",
					"tenant.apartments.read", "tenant.residents.read", "tenant.contracts.read",
					"tenant.services.read", "tenant.billing_periods.read", "tenant.invoices.read",
					"tenant.payments.read", "tenant.tenant_info.read",
					"tenant.payroll_batches.read", "tenant.payroll_batches.approve",
					"tenant.payroll_batches.reject",
					"tenant.refunds.read", "tenant.refunds.approve", "tenant.refunds.reject",
					"tenant.complaints.read",
					"tenant.documents.read", "tenant.documents.create", "tenant.documents.update",
					"tenant.documents.publish", "tenant.documents.archive",
					"tenant.reports.financial", "tenant.reports.profit", "tenant.reports.staff",
					"tenant.reports.population", "tenant.reports.infrastructure",
					"tenant.profile.read_own", "tenant.ai.use"
				}),

			new(
				ManagerRoleCode,
				"Quản lý",
				new[]
				{
					"tenant.settings.read", "tenant.roles.read", "tenant.reports.submit",
					"tenant.staff.read", "tenant.staff.create", "tenant.staff.update",
					InviteStaffPermissionCode, RevokeStaffInvitationPermissionCode,
					"tenant.staff.assign_role", "tenant.reports.create", "tenant.reports.profit",
					"tenant.attendance.qr.create",
					"tenant.residents.read", "tenant.residents.create", "tenant.residents.update",
					"tenant.contracts.read", "tenant.contracts.create", "tenant.contracts.update",
					"tenant.contracts.import", "tenant.contracts.renew",
					"tenant.services.read", "tenant.services.create", "tenant.services.update",
					"tenant.services.change_status", "tenant.reports.update",
					"tenant.billing_periods.read", "tenant.billing_periods.create",
					"tenant.billing_periods.update", "tenant.billing_periods.issue",
					"tenant.billing_periods.close", "tenant.reports.read",
					"tenant.payments.read", "tenant.payments.reconcile",
					"tenant.payroll_batches.read", "tenant.payroll_batches.create",
					"tenant.payroll_batches.update", "tenant.payroll_batches.submit",
					"tenant.payroll_batches.issue",
					"tenant.refunds.read", "tenant.refunds.create", "tenant.refunds.update",
					"tenant.refunds.submit", "tenant.refunds.issue",
					"tenant.complaints.read", "tenant.complaints.assign",
					"tenant.complaints.update", "tenant.complaints.resolve",
					"tenant.documents.read", "tenant.notifications.read",
					"tenant.reports.financial", "tenant.reports.staff",
					"tenant.reports.population", "tenant.reports.infrastructure",
					"tenant.profile.read_own", "tenant.ai.use"
				}),

			new(
				StaffRoleCode,
				"Nhân viên",
				new[]
				{
					"tenant.apartments.read", "tenant.apartments.create",
					"tenant.apartments.update", "tenant.payroll_batches.read",
					"tenant.apartments.update_status",
					"tenant.attendance.check_in",
					"tenant.residents.read", "tenant.residents.create", "tenant.residents.update",
					"tenant.contracts.read", "tenant.contracts.create", "tenant.contracts.update",
					"tenant.contracts.import", "tenant.contracts.renew",
					"tenant.services.read", "tenant.billing_periods.read",
					"tenant.invoices.read", "tenant.invoices.update", "tenant.invoices.send",
					"tenant.invoices.issue", "tenant.invoices.create",
					"tenant.payments.read", "tenant.payments.reconcile",
					"tenant.payroll_entries.read_own", "tenant.payroll_entries.confirm_own",
					"tenant.notifications.read",
					InviteResidentsPermissionCode,
					RevokeResidentInvitationPermissionCode,
					"tenant.complaints.read", "tenant.complaints.assign",
					"tenant.complaints.update", "tenant.complaints.resolve",
					"tenant.documents.read", "tenant.profile.read_own", "tenant.ai.use"
				}),

			new(
				ResidentRoleCode,
				"Cư dân",
				new[]
				{
					"tenant.apartments.read_own", "tenant.contracts.read_own",
					"tenant.services.read", "tenant.invoices.read_own", "tenant.payments.pay_own",
					"tenant.complaints.create", "tenant.complaints.read_own",
					"tenant.documents.read", "tenant.profile.read_own", "tenant.ai.use"
				})
		};
	}
}
