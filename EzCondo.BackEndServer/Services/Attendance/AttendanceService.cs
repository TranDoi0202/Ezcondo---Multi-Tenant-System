using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using EzCondo.BackEndServer.Contracts.Attendance;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Services.AccountInvitations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EzCondo.BackEndServer.Services.Attendance;

public sealed class AttendanceService(
	ApplicationDbContext dbContext,
	ICurrentIdentityContext currentIdentityContext,
	TimeProvider timeProvider,
	ILogger<AttendanceService> logger)
	: IAttendanceService
{
	private const int QrLifetimeSeconds = 30;
	private const string QrPrefix = "EZC|ATTENDANCE|v1|";
	private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

	public async Task<CreateAttendanceQrSessionResult> CreateQrSessionAsync(
		CancellationToken cancellationToken = default)
	{
		if (!TryGetTenantIdentity(out var managerId, out var tenantId))
		{
			return CreateAttendanceQrSessionResult.Failed(
				CreateAttendanceQrSessionFailure.InvalidIdentity);
		}

		var managerIsActive = await dbContext.Users
			.AsNoTracking()
			.AnyAsync(user =>
				user.Id == managerId &&
				user.TenantId == tenantId &&
				!user.IsDeleted &&
				user.Status == UserStatusEnum.Active &&
				dbContext.UserRoles.Any(userRole =>
					userRole.UserId == user.Id &&
					userRole.TenantId == tenantId &&
					userRole.Scope == RoleScopeEnum.Tenant &&
					userRole.RevokedAt == null &&
					!userRole.Role.IsDeleted &&
					userRole.Role.Scope == RoleScopeEnum.Tenant &&
					userRole.Role.TenantId == tenantId &&
					userRole.Role.Code == DbInitializer.ManagerRoleCode),
			cancellationToken);

		if (!managerIsActive)
		{
			return CreateAttendanceQrSessionResult.Failed(
				CreateAttendanceQrSessionFailure.QrGenerationForbidden);
		}

		if (!await IsTenantOperationalAsync(tenantId, cancellationToken))
		{
			return CreateAttendanceQrSessionResult.Failed(
				CreateAttendanceQrSessionFailure.TenantNotOperational);
		}

		var issuedAt = timeProvider.GetUtcNow();
		var expiresAt = issuedAt.AddSeconds(QrLifetimeSeconds);
		var businessDate = ToVietnamDate(issuedAt);
		var payload = QrPrefix + CreateOpaqueToken();

		var session = new AttendanceQrSession
		{
			Id = Guid.NewGuid(),
			TenantId = tenantId,
			CreatedByManagerId = managerId,
			TokenHash = ComputeTokenHash(payload),
			BusinessDate = businessDate,
			IssuedAt = issuedAt,
			ExpiresAt = expiresAt
		};

		dbContext.AttendanceQrSessions.Add(session);

		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException ex)
		{
			logger.LogError(
				ex,
				"Không thể lưu phiên QR chấm công cho tenant {TenantId}.",
				tenantId);

			return CreateAttendanceQrSessionResult.Failed(
				CreateAttendanceQrSessionFailure.PersistenceFailure);
		}

		return CreateAttendanceQrSessionResult.Success(
			new AttendanceQrSessionResponse(
				session.Id,
				payload,
				businessDate,
				issuedAt.ToOffset(VietnamOffset),
				expiresAt.ToOffset(VietnamOffset),
				QrLifetimeSeconds));
	}

	public async Task<CheckInAttendanceResult> CheckInAsync(
		CheckInAttendanceRequest request,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(request);

		if (request.ClientRequestId == Guid.Empty ||
			!TryNormalizePayload(request.QrPayload, out var payload))
		{
			return CheckInAttendanceResult.Failed(
				CheckInAttendanceFailure.InvalidRequest);
		}

		if (!TryGetTenantIdentity(out var staffId, out var tenantId))
		{
			return CheckInAttendanceResult.Failed(
				CheckInAttendanceFailure.InvalidIdentity);
		}

		var staff = await dbContext.Users
			.AsNoTracking()
			.Where(user =>
				user.Id == staffId &&
				user.TenantId == tenantId &&
				!user.IsDeleted &&
				user.Status == UserStatusEnum.Active)
			.Where(user => dbContext.UserRoles.Any(userRole =>
				userRole.UserId == user.Id &&
				userRole.TenantId == tenantId &&
				userRole.Scope == RoleScopeEnum.Tenant &&
				userRole.RevokedAt == null &&
				!userRole.Role.IsDeleted &&
				userRole.Role.Scope == RoleScopeEnum.Tenant &&
				userRole.Role.TenantId == tenantId &&
				userRole.Role.Code == DbInitializer.StaffRoleCode))
			.Select(user => new { user.Id, user.StaffStatus })
			.SingleOrDefaultAsync(cancellationToken);

		if (staff is null)
		{
			return CheckInAttendanceResult.Failed(
				CheckInAttendanceFailure.CheckInForbidden);
		}

		if (staff.StaffStatus != StaffStatusEnum.Working)
		{
			return CheckInAttendanceResult.Failed(
				CheckInAttendanceFailure.StaffNotWorking);
		}

		if (!await IsTenantOperationalAsync(tenantId, cancellationToken))
		{
			return CheckInAttendanceResult.Failed(
				CheckInAttendanceFailure.TenantNotOperational);
		}

		var now = timeProvider.GetUtcNow();
		var businessDate = ToVietnamDate(now);

		var idempotentRecord = await dbContext.StaffAttendanceRecords
			.AsNoTracking()
			.Where(record =>
				record.TenantId == tenantId &&
				record.StaffId == staffId &&
				record.ClientRequestId == request.ClientRequestId)
			.Select(ToResponseProjection())
			.SingleOrDefaultAsync(cancellationToken);

		if (idempotentRecord is not null)
		{
			return CheckInAttendanceResult.Success(idempotentRecord);
		}

		var qrSession = await dbContext.AttendanceQrSessions
			.AsNoTracking()
			.SingleOrDefaultAsync(session =>
				session.TenantId == tenantId &&
				session.TokenHash == ComputeTokenHash(payload),
			cancellationToken);

		if (qrSession is null)
		{
			return CheckInAttendanceResult.Failed(
				CheckInAttendanceFailure.QrNotFound);
		}

		if (qrSession.ExpiresAt <= now ||
			qrSession.BusinessDate != businessDate)
		{
			return CheckInAttendanceResult.Failed(
				CheckInAttendanceFailure.QrExpired);
		}

		var alreadyCheckedIn = await dbContext.StaffAttendanceRecords
			.AsNoTracking()
			.AnyAsync(record =>
				record.TenantId == tenantId &&
				record.StaffId == staffId &&
				record.AttendanceDate == businessDate,
			cancellationToken);

		if (alreadyCheckedIn)
		{
			return CheckInAttendanceResult.Failed(
				CheckInAttendanceFailure.AlreadyCheckedIn);
		}

		var attendance = new StaffAttendanceRecord
		{
			Id = Guid.NewGuid(),
			TenantId = tenantId,
			StaffId = staffId,
			AttendanceQrSessionId = qrSession.Id,
			AttendanceDate = businessDate,
			CheckInAt = now,
			Source = "qr",
			ClientRequestId = request.ClientRequestId
		};

		dbContext.StaffAttendanceRecords.Add(attendance);

		try
		{
			await dbContext.SaveChangesAsync(cancellationToken);
		}
		catch (DbUpdateException ex)
			when (ex.GetBaseException() is PostgresException postgres &&
				postgres.SqlState == PostgresErrorCodes.UniqueViolation)
		{
			var persistedRetry = await dbContext.StaffAttendanceRecords
				.AsNoTracking()
				.Where(record =>
					record.TenantId == tenantId &&
					record.StaffId == staffId &&
					record.ClientRequestId == request.ClientRequestId)
				.Select(ToResponseProjection())
				.SingleOrDefaultAsync(cancellationToken);

			if (persistedRetry is not null)
			{
				return CheckInAttendanceResult.Success(persistedRetry);
			}

			logger.LogInformation(
				"Bỏ qua lượt chấm công trùng của staff {StaffId} trong tenant {TenantId}.",
				staffId,
				tenantId);

			return CheckInAttendanceResult.Failed(
				CheckInAttendanceFailure.AlreadyCheckedIn);
		}
		catch (DbUpdateException ex)
		{
			logger.LogError(
				ex,
				"Không thể lưu chấm công của staff {StaffId} trong tenant {TenantId}.",
				staffId,
				tenantId);

			return CheckInAttendanceResult.Failed(
				CheckInAttendanceFailure.PersistenceFailure);
		}

		return CheckInAttendanceResult.Success(
			new CheckInAttendanceResponse(
				attendance.Id,
				staffId,
				businessDate,
				now.ToOffset(VietnamOffset),
				"present",
				"qr",
				"Chấm công thành công."));
	}

	private async Task<bool> IsTenantOperationalAsync(
		Guid tenantId,
		CancellationToken cancellationToken)
	{
		return await dbContext.Tenants
			.AsNoTracking()
			.AnyAsync(tenant =>
				tenant.Id == tenantId &&
				(tenant.Status == TenantStatusEnum.Trial ||
				 tenant.Status == TenantStatusEnum.Active),
			cancellationToken);
	}

	private bool TryGetTenantIdentity(out Guid userId, out Guid tenantId)
	{
		userId = Guid.Empty;
		tenantId = Guid.Empty;

		try
		{
			var identity = currentIdentityContext.GetRequired();
			if (identity.Scope != RoleScopeEnum.Tenant ||
				identity.TenantId is not Guid parsedTenantId)
			{
				return false;
			}

			userId = identity.UserId;
			tenantId = parsedTenantId;
			return true;
		}
		catch (UnauthorizedAccessException ex)
		{
			logger.LogWarning(ex, "Không xác định được tenant identity cho chấm công.");
			return false;
		}
	}

	private static bool TryNormalizePayload(string? value, out string payload)
	{
		payload = value?.Trim() ?? string.Empty;

		if (payload.Length < QrPrefix.Length + 16 ||
			payload.Length > 256 ||
			!payload.StartsWith(QrPrefix, StringComparison.Ordinal))
		{
			payload = string.Empty;
			return false;
		}

		var token = payload[QrPrefix.Length..];
		return token.Length >= 16 &&
			token.All(character =>
				char.IsAsciiLetterOrDigit(character) || character is '-' or '_');
	}

	private static string CreateOpaqueToken()
	{
		return Convert.ToHexString(RandomNumberGenerator.GetBytes(32))
			.ToLowerInvariant();
	}

	private static string ComputeTokenHash(string payload)
	{
		return Convert.ToHexString(
			SHA256.HashData(Encoding.UTF8.GetBytes(payload)))
			.ToLowerInvariant();
	}

	private static DateOnly ToVietnamDate(DateTimeOffset utcNow)
	{
		return DateOnly.FromDateTime(
			utcNow.ToOffset(VietnamOffset).DateTime);
	}

	private static Expression<Func<StaffAttendanceRecord, CheckInAttendanceResponse>>
		ToResponseProjection()
	{
		return record => new CheckInAttendanceResponse(
			record.Id,
			record.StaffId,
			record.AttendanceDate,
			record.CheckInAt,
			record.Source == "qr" ? "present" : "unknown",
			record.Source,
			"Chấm công đã được ghi nhận.");
	}
}
