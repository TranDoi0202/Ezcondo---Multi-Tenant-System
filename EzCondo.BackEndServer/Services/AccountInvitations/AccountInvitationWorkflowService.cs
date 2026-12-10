using EzCondo.BackEndServer.Contracts.AccountInvitations;
using EzCondo.BackEndServer.Contracts.Managers;
using EzCondo.BackEndServer.Contracts.Staff;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaSecurity;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Email;
using EzCondo.BackEndServer.Infrastructure.Invitations;
using EzCondo.BackEndServer.Services.Invitations;
using EzCondo.BackEndServer.Services.Staff;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;

namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public sealed class AccountInvitationWorkflowService(
		ApplicationDbContext dbcontext,
		UserManager<User> userManager,
		IInvitationTokenService tokenService,
		IInvitationTargetResolver targetResolver,
		IInvitationDeliveryService deliveryService,
		ITemporaryPasswordGenerator temporaryPasswordGenerator,
		TimeProvider timeProvider,
		ILogger<AccountInvitationWorkflowService> logger)
		: IAccountInvitationWorkflowService
	{
		public async Task<CreateAccountInvitationResult> CreateTenantAdminAsync(
			Guid tenantId,
			CreateTenantAdminRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			var resolutionResult = await targetResolver.ResolveAsync(
				AccountInvitationOperation.PlatformToTenantAdmin,
				tenantId,
				cancellationToken);

			if (!resolutionResult.IsSuccess ||
				resolutionResult.Value is null)
			{
				return CreateAccountInvitationResult.Failed(
					resolutionResult.Failure);
			}

			var resolution = resolutionResult.Value;

			var rawEmail = request.Email?.Trim().ToLowerInvariant();

			var rawFullName = request.FullName?.Trim();

			if (string.IsNullOrWhiteSpace(rawEmail) ||
				string.IsNullOrWhiteSpace(rawFullName))
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.InvalidOperation);
			}

			var email = rawEmail.ToLowerInvariant();

			var fullName = rawFullName;

			var citizenId = string.IsNullOrWhiteSpace(request.CitizenId)
				? null
				: request.CitizenId.Trim();

			var phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
				? null
				: request.PhoneNumber.Trim();

			if (string.IsNullOrWhiteSpace(email) ||
				string.IsNullOrWhiteSpace(fullName))
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.InvalidOperation);
			}

			var now = timeProvider.GetUtcNow();

			await using var transaction =
				await dbcontext.Database.BeginTransactionAsync(cancellationToken);

			var tenant = await dbcontext.Tenants
				.FromSqlInterpolated(
					$"""
					SELECT *
					FROM platform.tenants
					WHERE id = {resolution.TenantId}
					FOR UPDATE
					""")
				.SingleOrDefaultAsync(cancellationToken);

			if (tenant is null)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.TenantNotFound);
			}

			var tenantAvailable =
				tenant.Status == TenantStatusEnum.Active ||
				(
					tenant.Status == TenantStatusEnum.Trial &&
					tenant.TrialEndsAt.HasValue &&
					tenant.TrialEndsAt.Value > now
				);

			if (!tenantAvailable)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.TenantUnavailable);
			}

			var actorActive = await dbcontext.Users
				.AnyAsync(x =>
					x.Id == resolution.ActorId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active &&
					(
						(
							resolution.TargetRoleCode ==
								DbInitializer.TenantAdminRoleCode &&
							x.TenantId == null
						)
						||
						(
							resolution.TargetRoleCode !=
								DbInitializer.TenantAdminRoleCode &&
								x.TenantId == resolution.TenantId
						)
					),
				cancellationToken);

			if (!actorActive)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.InvalidIdentity);
			}

			var tenantAdminAlreadyExists =
				await HasActiveTenantRoleAsync(
					resolution.TenantId,
					DbInitializer.TenantAdminRoleCode,
					cancellationToken);

			if (tenantAdminAlreadyExists)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.TargetUserAlreadyActive);
			}

			var activeInvitationExists = await dbcontext.Invitations
				.AnyAsync(x =>
					x.TenantId == resolution.TenantId &&
					x.RoleId == resolution.TargetRoleId &&
					!x.IsDeleted &&
					x.RevokedAt == null &&
					(
						x.Status == InvitationStatusEnum.PendingDelivery ||
						x.Status == InvitationStatusEnum.Sent
					)
					&&
					(
						resolution.TargetRoleCode ==
							DbInitializer.TenantAdminRoleCode ||
						x.Email == email
					),
				cancellationToken);

			if (activeInvitationExists)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.ActiveInvitationAlreadyExists);
			}

			var temporaryPassword = temporaryPasswordGenerator.Generate();

			var normalizedEmail =
				userManager.NormalizeEmail(email);

			var targetUser =
				await dbcontext.Users
					.SingleOrDefaultAsync(
						x =>
							x.TenantId == resolution.TenantId &&
							x.NormalizedEmail == normalizedEmail &&
							!x.IsDeleted,
						cancellationToken);

			if (targetUser is not null)
			{
				var reusable =
					targetUser.TenantId == resolution.TenantId &&
					!targetUser.IsDeleted &&
					targetUser.Status == UserStatusEnum.Inviting &&
					!await userManager.HasPasswordAsync(targetUser) &&
					!await dbcontext.UserRoles.AnyAsync(
						x =>
							x.UserId == targetUser.Id &&
							x.RevokedAt == null,
						cancellationToken);

				if (!reusable)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.EmailAlreadyAssigned);
				}

				targetUser.FullName = fullName;
				targetUser.CitizenId = citizenId;
				targetUser.PhoneNumber = phoneNumber;
				targetUser.DateOfBirth = request.DateOfBirth;

				targetUser.Status = UserStatusEnum.Active;
				targetUser.EmailConfirmed = true;
				targetUser.LockoutEnabled = true;
				targetUser.FirstPasswordSetAt = null;

				var addPasswordResult =
					await userManager.AddPasswordAsync(
						targetUser,
						temporaryPassword);

				if (!addPasswordResult.Succeeded)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.InvalidOperation);
				}

				var updateResult =
					await userManager.UpdateAsync(targetUser);

				if (!updateResult.Succeeded)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.InvalidOperation);
				}
			}
			else
			{
				var targetUserId = Guid.NewGuid();

				targetUser = new User
				{
					Id = targetUserId,
					UserName = BuildInternalUserName(
						resolution.TenantId,
						targetUserId),
					Email = email,
					FullName = fullName,
					CitizenId = citizenId,
					PhoneNumber = phoneNumber,
					DateOfBirth = request.DateOfBirth,
					TenantId = resolution.TenantId,
					Status = UserStatusEnum.Active,
					EmailConfirmed = true,
					LockoutEnabled = true,
					FirstPasswordSetAt = null,
					CreatedAt = now
				};

				var createResult =
					await userManager.CreateAsync(
						targetUser,
						temporaryPassword);

				if (!createResult.Succeeded)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.InvalidOperation);
				}
			}

			if (phoneNumber is not null &&
				await dbcontext.Users.AnyAsync(
					x =>
						x.Id != targetUser.Id &&
						x.PhoneNumber == phoneNumber &&
						!x.IsDeleted,
					cancellationToken))
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.PhoneAlreadyAssigned);
			}

			if (citizenId is not null &&
				await dbcontext.Users.AnyAsync(
					x =>
						x.Id != targetUser.Id &&
						x.TenantId == resolution.TenantId &&
						x.CitizenId == citizenId &&
						!x.IsDeleted,
					cancellationToken))
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.CitizenIdAlreadyAssigned);
			}

			

			var generatedToken = tokenService.Generate();

			var invitation = new Invitation
			{
				Id = Guid.NewGuid(),
				TenantId = resolution.TenantId,
				RoleId = resolution.TargetRoleId,
				TargetUserId = targetUser.Id,
				CreatedBy = resolution.ActorId,
				Email = email,
				TokenHash = generatedToken.Hash,
				Status = InvitationStatusEnum.PendingDelivery,
				CreatedAt = now,
				ExpiresAt = DateTimeOffset.MaxValue
			};

			try
			{
				dbcontext.Invitations.Add(invitation);

				await dbcontext.SaveChangesAsync(cancellationToken);

				dbcontext.UserRoles.Add(
					new UserRole
					{
						Id = Guid.NewGuid(),
						Scope = RoleScopeEnum.Tenant,
						TenantId = resolution.TenantId,
						UserId = targetUser.Id,
						RoleId = resolution.TargetRoleId,
						GrantedByUserId = resolution.ActorId,
						GrantedAt = now,
						RevokedAt = null
					});

				await dbcontext.SaveChangesAsync(cancellationToken);
				await transaction.CommitAsync(cancellationToken);
			}
			catch (DbUpdateException exception)
				when (exception.InnerException is
						PostgresException postgresException &&
					postgresException.SqlState ==
						PostgresErrorCodes.UniqueViolation)
			{
				logger.LogWarning(
					exception,
					"Lời mời bị trùng do concurrency. TenantId: {TenantId}",
					resolution.TenantId);

				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.ConcurrencyConflict);
			}

			var emailMessage =
				new InvitationEmailMessage(
					RecipientEmail: email,
					RecipientName: targetUser.FullName,
					TenantName: tenant.LegalName,
					TenantSlug: tenant.Slug,
					RecipientType: InvitationRecipientType.TenantAdmin,
					RawToken: string.Empty,
					TokenExpiresAt: DateTimeOffset.MaxValue,
					TemporaryPassword: temporaryPassword);

			await deliveryService.DeliverAsync(
				invitation,
				emailMessage,
				CancellationToken.None);

			return CreateAccountInvitationResult.Success(
				new AccountInvitationResponse(
					invitation.Id,
					resolution.TenantId,
					targetUser.Id,
					resolution.TargetRoleId,
					resolution.TargetRoleCode,
					email,
					targetUser.FullName,
					invitation.Status,
					invitation.ExpiresAt,
					invitation.EmailSentAt,
					invitation.EmailSendAttemptCount,
					invitation.ApartmentId,
					invitation.ContractId));
		}

		public async Task<CreateAccountInvitationResult> CreateResidentAsync(
			Guid apartmentId,
			CreateTenantResidentRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if (apartmentId == Guid.Empty)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.InvalidOperation);
			}

			var email = request.Email?.Trim().ToLowerInvariant();
			var fullName = request.FullName?.Trim();

			var citizenId = string.IsNullOrWhiteSpace(request.CitizenId)
				? null
				: request.CitizenId.Trim();

			var phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
				? null
				: request.PhoneNumber.Trim();

			if (string.IsNullOrWhiteSpace(email) ||
				string.IsNullOrWhiteSpace(fullName))
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.InvalidOperation);
			}

			var resolutionResult =
				await targetResolver.ResolveAsync(
					AccountInvitationOperation.StaffToResident,
					routeTenantId: null,
					cancellationToken);

			if (!resolutionResult.IsSuccess ||
				resolutionResult.Value is null)
			{
				return CreateAccountInvitationResult.Failed(
					resolutionResult.Failure);
			}

			var resolution = resolutionResult.Value;
			var now = timeProvider.GetUtcNow();

			await using var transaction =
				await dbcontext.Database.BeginTransactionAsync(
					cancellationToken);

			var tenant = await dbcontext.Tenants
				.FromSqlInterpolated(
					$"""
            SELECT *
            FROM platform.tenants
            WHERE id = {resolution.TenantId}
            FOR UPDATE
            """)
				.SingleOrDefaultAsync(cancellationToken);

			if (tenant is null)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.TenantNotFound);
			}

			var tenantAvailable =
				tenant.Status == TenantStatusEnum.Active ||
				(
					tenant.Status == TenantStatusEnum.Trial &&
					tenant.TrialEndsAt.HasValue &&
					tenant.TrialEndsAt.Value > now
				);

			if (!tenantAvailable)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.TenantUnavailable);
			}

			var apartment = await dbcontext.Apartments
				.FromSqlInterpolated(
					$"""
            SELECT *
            FROM tenant.apartments
            WHERE id = {apartmentId}
              AND tenant_id = {resolution.TenantId}
              AND is_deleted = false
            FOR UPDATE
            """)
				.SingleOrDefaultAsync(cancellationToken);

			if (apartment is null)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.ApartmentNotFound);
			}

			if (apartment.OccupancyStatus !=
				ApartmentOccupancyStatusEnum.Contracted)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.ApartmentNotContracted);
			}

			if (apartment.ApartmentRenter.HasValue)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.ApartmentAlreadyHasResident);
			}

			var activeApartmentInvitationExists =
				await dbcontext.Invitations.AnyAsync(
				x =>
					x.TenantId == resolution.TenantId &&
					x.RoleId == resolution.TargetRoleId &&
					x.ApartmentId == apartmentId &&
					!x.IsDeleted &&
					x.RevokedAt == null &&
					x.ExpiresAt > now &&
					(
						x.Status == InvitationStatusEnum.PendingDelivery ||
						x.Status == InvitationStatusEnum.Sent
					),
				cancellationToken);

			if (activeApartmentInvitationExists)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.ActiveInvitationAlreadyExists);
			}

			var apartmentContracts = await dbcontext.Contracts
				.FromSqlInterpolated(
					$"""
            SELECT *
            FROM tenant.contracts
            WHERE tenant_id = {resolution.TenantId}
              AND apartment_id = {apartmentId}
              AND is_deleted = false
            FOR UPDATE
            """)
				.ToListAsync(cancellationToken);

			if (apartmentContracts.Count == 0)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.ContractNotFound);
			}

			var activeContracts = apartmentContracts
				.Where(x =>
					x.StartsAt <= now &&
					x.EndsAt > now)
				.ToList();

			if (activeContracts.Count == 0)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.ContractNotActive);
			}

			if (activeContracts.Count > 1)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.MultipleActiveContracts);
			}

			var contract = activeContracts[0];

			if (contract.ResidentId.HasValue)
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.ContractAlreadyAssigned);
			}

			var temporaryPassword = temporaryPasswordGenerator.Generate();
			
			var normalizedEmail =
				userManager.NormalizeEmail(email);

			var targetUser =
				await dbcontext.Users.SingleOrDefaultAsync(
					x =>
						x.TenantId == resolution.TenantId &&
						x.NormalizedEmail == normalizedEmail &&
						!x.IsDeleted,
					cancellationToken);

			if (targetUser is not null)
			{
				var reusable =
					targetUser.TenantId == resolution.TenantId &&
					!targetUser.IsDeleted &&
					targetUser.Status == UserStatusEnum.Inviting &&
					!await userManager.HasPasswordAsync(targetUser) &&
					!await dbcontext.UserRoles.AnyAsync(
						x =>
							x.UserId == targetUser.Id &&
							x.Scope == RoleScopeEnum.Tenant &&
							x.TenantId == resolution.TenantId &&
							x.RevokedAt == null,
						cancellationToken);

				if (!reusable)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.EmailAlreadyAssigned);
				}

				targetUser.FullName = fullName;
				targetUser.CitizenId = citizenId;
				targetUser.PhoneNumber = phoneNumber;
				targetUser.DateOfBirth = request.DateOfBirth;

				targetUser.Status = UserStatusEnum.Active;
				targetUser.EmailConfirmed = true;
				targetUser.FirstPasswordSetAt = null;

				var addPasswordResult =
					await userManager.AddPasswordAsync(
						targetUser,
						temporaryPassword);

				if (!addPasswordResult.Succeeded)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.InvalidOperation);
				}

				var updateResult =
					await userManager.UpdateAsync(targetUser);

				if (!updateResult.Succeeded)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.InvalidOperation);
				}
			}
			else
			{
				var targetUserId = Guid.NewGuid();

				targetUser = new User
				{
					Id = targetUserId,
					UserName = BuildInternalUserName(
						resolution.TenantId,
						targetUserId),
					Email = email,
					FullName = fullName,
					CitizenId = citizenId,
					PhoneNumber = phoneNumber,
					DateOfBirth = request.DateOfBirth,
					TenantId = resolution.TenantId,
					Status = UserStatusEnum.Active,
					EmailConfirmed = true,
					FirstPasswordSetAt = null,
					LockoutEnabled = true,
					CreatedAt = now
				};

				var createResult =
					await userManager.CreateAsync(
						targetUser,
						temporaryPassword);

				if (!createResult.Succeeded)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.InvalidOperation);
				}
			}

			if (phoneNumber is not null &&
				await dbcontext.Users.AnyAsync(
					x =>
						x.Id != targetUser.Id &&
						x.PhoneNumber == phoneNumber &&
						!x.IsDeleted,
					cancellationToken))
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.PhoneAlreadyAssigned);
			}

			if (citizenId is not null &&
				await dbcontext.Users.AnyAsync(
					x =>
						x.Id != targetUser.Id &&
						x.TenantId == resolution.TenantId &&
						x.CitizenId == citizenId &&
						!x.IsDeleted,
					cancellationToken))
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.CitizenIdAlreadyAssigned);
			}

			contract.ResidentId = targetUser.Id;
			apartment.ApartmentRenter = targetUser.Id;
			apartment.OccupancyStatus =
				ApartmentOccupancyStatusEnum.ResidentAssigned;

			dbcontext.UserRoles.Add(
				new UserRole
				{
					Id = Guid.NewGuid(),
					Scope = RoleScopeEnum.Tenant,
					TenantId = resolution.TenantId,
					UserId = targetUser.Id,
					RoleId = resolution.TargetRoleId,
					GrantedByUserId = resolution.ActorId,
					GrantedAt = now,
					RevokedAt = null
				});

			var generatedToken = tokenService.Generate();

			var invitation = new Invitation
			{
				Id = Guid.NewGuid(),
				TenantId = resolution.TenantId,
				RoleId = resolution.TargetRoleId,
				TargetUserId = targetUser.Id,
				CreatedBy = resolution.ActorId,
				Email = email,
				TokenHash = generatedToken.Hash,
				Status = InvitationStatusEnum.PendingDelivery,
				CreatedAt = now,
				ExpiresAt = DateTimeOffset.MaxValue,
				ApartmentId = apartmentId,
				ContractId = contract.Id
			};

			dbcontext.Invitations.Add(invitation);

			try
			{
				await dbcontext.SaveChangesAsync(cancellationToken);
				await transaction.CommitAsync(cancellationToken);
			}
			catch (DbUpdateException exception)
			{
				logger.LogWarning(
					exception,
					"Không thể tạo lời mời Resident. TenantId={TenantId}",
					resolution.TenantId);

				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.ConcurrencyConflict);
			}

			var emailMessage = new InvitationEmailMessage(
				RecipientEmail: email,
				RecipientName: fullName,
				TenantName: tenant.LegalName,
				TenantSlug: tenant.Slug,
				RecipientType: InvitationRecipientType.Resident,
				RawToken: string.Empty,
				TokenExpiresAt: DateTimeOffset.MaxValue,
				TemporaryPassword: temporaryPassword);

			await deliveryService.DeliverAsync(
				invitation,
				emailMessage,
				CancellationToken.None);

			return CreateAccountInvitationResult.Success(
				new AccountInvitationResponse(
					invitation.Id,
					resolution.TenantId,
					targetUser.Id,
					resolution.TargetRoleId,
					resolution.TargetRoleCode,
					email,
					targetUser.FullName,
					invitation.Status,
					invitation.ExpiresAt,
					invitation.EmailSentAt,
					invitation.EmailSendAttemptCount,
					invitation.ApartmentId,
					invitation.ContractId));
		}

		public async Task<ManagerProfileResult> CreateManagerAsync(
			CreateManagerProfileRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			var email = request.Email?.Trim().ToLowerInvariant();

			var fullName = request.FullName?.Trim();

			var phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
				? null
				: request.PhoneNumber.Trim();

			var citizenId = string.IsNullOrWhiteSpace(request.CitizenId)
				? null
				: request.CitizenId.Trim();

			var bankName = string.IsNullOrWhiteSpace(request.BankName)
				? null
				: request.BankName.Trim();

			var bankAccountNumber = string.IsNullOrWhiteSpace(request.BankAccountNumber)
				? null
				: request.BankAccountNumber.Trim();

			if ((bankName is null) != (bankAccountNumber is null))
			{
				return ManagerProfileResult.Failed(
					ManagerProfileFailure.InvalidRequest);
			}

			if (string.IsNullOrWhiteSpace(email) ||
				string.IsNullOrWhiteSpace(fullName))
			{
				return ManagerProfileResult.Failed(
					ManagerProfileFailure.InvalidRequest);
			}

			var resolutionResult =
				await targetResolver.ResolveAsync(
					AccountInvitationOperation.TenantAdminToManager,
					routeTenantId: null,
					cancellationToken);

			if (!resolutionResult.IsSuccess ||
				resolutionResult.Value is null)
			{
				return ManagerProfileResult.Failed(
					MapResolutionFailure(
						resolutionResult.Failure));
			}

			var resolution = resolutionResult.Value;
			var now = timeProvider.GetUtcNow();

			await using var transaction =
				await dbcontext.Database.BeginTransactionAsync(
					cancellationToken);

			var tenant = await dbcontext.Tenants
				.FromSqlInterpolated(
					$"""
            SELECT *
            FROM platform.tenants
            WHERE id = {resolution.TenantId}
            FOR UPDATE
            """)
				.SingleOrDefaultAsync(cancellationToken);

			if (tenant is null)
			{
				return ManagerProfileResult.Failed(
					ManagerProfileFailure.TenantNotFound);
			}

			var tenantAvailable =
				tenant.Status == TenantStatusEnum.Active ||
				(
					tenant.Status == TenantStatusEnum.Trial &&
					tenant.TrialEndsAt.HasValue &&
					tenant.TrialEndsAt.Value > now
				);

			if (!tenantAvailable)
			{
				return ManagerProfileResult.Failed(
					ManagerProfileFailure.TenantUnavailable);
			}

			var managerExists =
				await HasActiveTenantRoleAsync(
					resolution.TenantId,
					DbInitializer.ManagerRoleCode,
					cancellationToken);

			if (managerExists)
			{
				return ManagerProfileResult.Failed(
					ManagerProfileFailure.ManagerAlreadyExists);
			}

			var pendingInvitationExists =
				await dbcontext.Invitations.AnyAsync(
					x =>
						x.TenantId == resolution.TenantId &&
						x.RoleId == resolution.TargetRoleId &&
						!x.IsDeleted &&
						(
							x.Status == InvitationStatusEnum.PendingDelivery ||
							x.Status == InvitationStatusEnum.Sent
						),
					cancellationToken);

			if (pendingInvitationExists)
			{
				return ManagerProfileResult.Failed(
					ManagerProfileFailure.ActiveInvitationAlreadyExists);
			}

			var normalizedEmail =
				userManager.NormalizeEmail(email);

			var existingUser =
				await dbcontext.Users.SingleOrDefaultAsync(
					x =>
						x.TenantId == resolution.TenantId &&
						x.NormalizedEmail == normalizedEmail &&
						!x.IsDeleted,
					cancellationToken);

			if (existingUser is not null)
			{
				return ManagerProfileResult.Failed(
					ManagerProfileFailure.EmailAlreadyAssigned);
			}

			if (phoneNumber is not null &&
				await dbcontext.Users.AnyAsync(
					x =>
						x.PhoneNumber == phoneNumber &&
						!x.IsDeleted,
					cancellationToken))
			{
				return ManagerProfileResult.Failed(
					ManagerProfileFailure.PhoneAlreadyAssigned);
			}

			if (citizenId is not null &&
				await dbcontext.Users.AnyAsync(
					x =>
						x.TenantId == resolution.TenantId &&
						x.CitizenId == citizenId &&
						!x.IsDeleted,
					cancellationToken))
			{
				return ManagerProfileResult.Failed(
					ManagerProfileFailure.CitizenIdAlreadyAssigned);
			}

			var temporaryPassword =
				temporaryPasswordGenerator.Generate();

			var managerId = Guid.NewGuid();

			var manager = new User
			{
				Id = managerId,
				UserName = BuildInternalUserName(
					resolution.TenantId,
					managerId),
				Email = email,
				FullName = fullName,
				PhoneNumber = phoneNumber,
				DateOfBirth = request.DateOfBirth,
				CitizenId = citizenId,
				EmployeementContract =
					request.EmploymentContract,
				BankName = bankName,
				BankAccountNumber = bankAccountNumber,
				TenantId = resolution.TenantId,
				Status = UserStatusEnum.Active,
				StaffStatus = StaffStatusEnum.Working,
				EmailConfirmed = true,
				LockoutEnabled = true,
				FirstPasswordSetAt = null,
				CreatedAt = now
			};

			var createUserResult =
				await userManager.CreateAsync(
					manager,
					temporaryPassword);

			if (!createUserResult.Succeeded)
			{
				logger.LogWarning(
					"Không thể tạo tài khoản Manager {Email}: {Errors}",
					email,
					string.Join(
						"; ",
						createUserResult.Errors.Select(
							x => x.Description)));

				return ManagerProfileResult.Failed(
					ManagerProfileFailure.InvalidRequest);
			}

			dbcontext.UserRoles.Add(
				new UserRole
				{
					Id = Guid.NewGuid(),
					Scope = RoleScopeEnum.Tenant,
					TenantId = resolution.TenantId,
					UserId = manager.Id,
					RoleId = resolution.TargetRoleId,
					GrantedByUserId = resolution.ActorId,
					GrantedAt = now
				});

			var generatedToken = tokenService.Generate();

			var invitation = new Invitation
			{
				Id = Guid.NewGuid(),
				TenantId = resolution.TenantId,
				RoleId = resolution.TargetRoleId,
				TargetUserId = manager.Id,
				CreatedBy = resolution.ActorId,
				Email = email,
				TokenHash = generatedToken.Hash,

				// Credentials-first: token không dùng để kích hoạt.
				// MaxValue biểu diễn lời mời không hết hạn trong demo.
				ExpiresAt = DateTimeOffset.MaxValue,

				Status = InvitationStatusEnum.PendingDelivery,
				CreatedAt = now
			};

			dbcontext.Invitations.Add(invitation);

			try
			{
				await dbcontext.SaveChangesAsync(
					cancellationToken);

				await transaction.CommitAsync(
					cancellationToken);
			}
			catch (DbUpdateException exception)
			{
				logger.LogWarning(
					exception,
					"Không thể tạo Manager do concurrency. " +
					"TenantId={TenantId}",
					resolution.TenantId);

				return ManagerProfileResult.Failed(
					ManagerProfileFailure.ConcurrencyConflict);
			}

			var emailMessage =
				new InvitationEmailMessage(
					RecipientEmail: email,
					RecipientName: fullName,
					TenantName: tenant.LegalName,
					TenantSlug: tenant.Slug,
					RecipientType: InvitationRecipientType.Manager,
					RawToken: string.Empty,

					TokenExpiresAt: DateTimeOffset.MaxValue,
					TemporaryPassword: temporaryPassword);

			await deliveryService.DeliverAsync(
				invitation,
				emailMessage,
				CancellationToken.None);

			return ManagerProfileResult.Success(
				new ManagerProfileResponse(
					invitation.Id,
					manager.Id,
					resolution.TenantId,
					email,
					fullName,
					manager.Status,
					manager.StaffStatus!.Value,
					invitation.Status,
					invitation.EmailSentAt,
					RequiresPasswordChange: true));
		}

		public async Task<ResendManagerInvitationEmailResult>
			ResendManagerInvitationEmailAsync(
		CancellationToken cancellationToken = default)
		{
			var resolutionResult =
				await targetResolver.ResolveAsync(
					AccountInvitationOperation.TenantAdminToManager,
					routeTenantId: null,
					cancellationToken);

			if (!resolutionResult.IsSuccess ||
				resolutionResult.Value is null)
			{
				return ResendManagerInvitationEmailResult.Failed(
					MapResendResolutionFailure(
						resolutionResult.Failure));
			}

			var resolution = resolutionResult.Value;
			var now = timeProvider.GetUtcNow();

			await using var transaction =
				await dbcontext.Database.BeginTransactionAsync(
					cancellationToken);

			var tenant = await dbcontext.Tenants
				.FromSqlInterpolated(
					$"""
            SELECT *
            FROM platform.tenants
            WHERE id = {resolution.TenantId}
            FOR UPDATE
            """)
				.SingleOrDefaultAsync(cancellationToken);

			if (tenant is null)
			{
				return ResendManagerInvitationEmailResult.Failed(
					ResendManagerInvitationEmailFailure.TenantNotFound);
			}

			var tenantAvailable =
				tenant.Status == TenantStatusEnum.Active ||
				(
					tenant.Status == TenantStatusEnum.Trial &&
					tenant.TrialEndsAt.HasValue &&
					tenant.TrialEndsAt.Value > now
				);

			if (!tenantAvailable)
			{
				return ResendManagerInvitationEmailResult.Failed(
					ResendManagerInvitationEmailFailure.TenantUnavailable);
			}

			var managerAssignment =
				await dbcontext.UserRoles
					.Include(x => x.User)
					.Include(x => x.Role)
					.SingleOrDefaultAsync(
						x =>
							x.Scope == RoleScopeEnum.Tenant &&
							x.TenantId == resolution.TenantId &&
							x.RevokedAt == null &&
							x.Role.Scope == RoleScopeEnum.Tenant &&
							x.Role.TenantId == resolution.TenantId &&
							x.Role.Id == resolution.TargetRoleId &&
							x.Role.Code == DbInitializer.ManagerRoleCode &&
							!x.Role.IsDeleted &&
							!x.User.IsDeleted,
						cancellationToken);

			if (managerAssignment is null)
			{
				return ResendManagerInvitationEmailResult.Failed(
					ResendManagerInvitationEmailFailure.ManagerNotFound);
			}

			var manager = managerAssignment.User;

			if (manager.Status != UserStatusEnum.Active)
			{
				return ResendManagerInvitationEmailResult.Failed(
					ResendManagerInvitationEmailFailure.ManagerNotFound);
			}

			if (manager.StaffStatus != StaffStatusEnum.Working)
			{
				return ResendManagerInvitationEmailResult.Failed(
					ResendManagerInvitationEmailFailure.ManagerNotWorking);
			}

			if (manager.FirstPasswordSetAt.HasValue)
			{
				return ResendManagerInvitationEmailResult.Failed(
					ResendManagerInvitationEmailFailure.ManagerAlreadyActivated);
			}

			var invitation =
				await dbcontext.Invitations
					.SingleOrDefaultAsync(
						x =>
							x.TenantId == resolution.TenantId &&
							x.RoleId == resolution.TargetRoleId &&
							x.TargetUserId == manager.Id &&
							!x.IsDeleted &&
							(
								x.Status == InvitationStatusEnum.PendingDelivery ||
								x.Status == InvitationStatusEnum.Sent
							),
						cancellationToken);

			if (invitation is null)
			{
				return ResendManagerInvitationEmailResult.Failed(
					ResendManagerInvitationEmailFailure.InvitationNotFound);
			}

			var temporaryPassword =
				temporaryPasswordGenerator.Generate();

			try
			{
				var resetToken =
					await userManager.GeneratePasswordResetTokenAsync(
						manager);

				var resetResult =
					await userManager.ResetPasswordAsync(
						manager,
						resetToken,
						temporaryPassword);

				if (!resetResult.Succeeded)
				{
					logger.LogWarning(
						"Không thể reset mật khẩu tạm cho Manager {UserId}: {Errors}",
						manager.Id,
						string.Join(
							"; ",
							resetResult.Errors.Select(
								x => x.Description)));

					await transaction.RollbackAsync(
						CancellationToken.None);

					return ResendManagerInvitationEmailResult.Failed(
						ResendManagerInvitationEmailFailure.PasswordResetFailed);
				}

				manager.FirstPasswordSetAt = null;
				manager.UpdatedAt = now;

				await dbcontext.SaveChangesAsync(
					cancellationToken);

				await transaction.CommitAsync(
					cancellationToken);
			}
			catch (DbUpdateException exception)
			{
				logger.LogWarning(
					exception,
					"Không thể gửi lại email Manager do lỗi concurrency. " +
					"TenantId={TenantId}, ManagerId={ManagerId}",
					resolution.TenantId,
					manager.Id);

				await transaction.RollbackAsync(
					CancellationToken.None);

				return ResendManagerInvitationEmailResult.Failed(
					ResendManagerInvitationEmailFailure.ConcurrencyConflict);
			}
			catch
			{
				await transaction.RollbackAsync(
					CancellationToken.None);
				throw;
			}

			var emailMessage =
				new InvitationEmailMessage(
					RecipientEmail: manager.Email!,
					RecipientName: manager.FullName,
					TenantName: tenant.LegalName,
					TenantSlug: tenant.Slug,
					RecipientType: InvitationRecipientType.Manager,

					// Email credentials không sử dụng token.
					RawToken: string.Empty,

					TokenExpiresAt: invitation.ExpiresAt,
					TemporaryPassword: temporaryPassword);

			await deliveryService.DeliverAsync(
				invitation,
				emailMessage,
				CancellationToken.None);

			return ResendManagerInvitationEmailResult.Success(
				new ResendManagerInvitationEmailResponse(
					invitation.Id,
					manager.Id,
					resolution.TenantId,
					manager.Email!,
					manager.FullName,
					invitation.Status,
					invitation.EmailSentAt,
					invitation.EmailSendAttemptCount,
					RequiresPasswordChange: true));
		}

		public async Task<StaffProfileResult> CreateStaffAsync(
			CreateStaffProfileRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			var email = request.Email?.Trim().ToLowerInvariant();
			var fullName = request.FullName?.Trim();

			var phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
				? null
				: request.PhoneNumber.Trim();

			var citizenId = string.IsNullOrWhiteSpace(request.CitizenId)
				? null
				: request.CitizenId.Trim();

			var bankName = string.IsNullOrWhiteSpace(request.BankName)
				? null
				: request.BankName.Trim();

			var bankAccountNumber =
				string.IsNullOrWhiteSpace(request.BankAccountNumber)
					? null
					: request.BankAccountNumber.Trim();

			if (string.IsNullOrWhiteSpace(email) ||
				string.IsNullOrWhiteSpace(fullName))
			{
				return StaffProfileResult.Failed(
					StaffProfileFailure.InvalidRequest);
			}

			if ((bankName is null) !=
				(bankAccountNumber is null))
			{
				return StaffProfileResult.Failed(
					StaffProfileFailure.InvalidRequest);
			}

			if (request.MonthlyBaseSalary <= 0)
			{
				return StaffProfileResult.Failed(
					StaffProfileFailure.InvalidRequest);
			}

			var standardWorkingDays =
				request.StandardWorkingDays ??
				StaffSalaryCalculator.StandardWorkingDays;

			if (standardWorkingDays < 1 ||
				standardWorkingDays > 31)
			{
				return StaffProfileResult.Failed(
					StaffProfileFailure.InvalidRequest);
			}

			var standardDailySalary =
				StaffSalaryCalculator.CalculateStandardDailySalary(
					request.MonthlyBaseSalary);

			var resolutionResult =
				await targetResolver.ResolveAsync(
					AccountInvitationOperation.ManagerToStaff,
					routeTenantId: null,
					cancellationToken);

			if (!resolutionResult.IsSuccess ||
				resolutionResult.Value is null)
			{
				return StaffProfileResult.Failed(
					resolutionResult.Failure switch
					{
						CreateAccountInvitationFailure.InvalidIdentity =>
							StaffProfileFailure.InvalidIdentity,

						CreateAccountInvitationFailure.ActorNotAllowed =>
							StaffProfileFailure.ActorNotAllowed,

						CreateAccountInvitationFailure.TenantNotFound =>
							StaffProfileFailure.TenantNotFound,

						CreateAccountInvitationFailure.TenantUnavailable =>
							StaffProfileFailure.TenantUnavailable,

						CreateAccountInvitationFailure.TargetRoleNotFound =>
							StaffProfileFailure.TargetRoleNotFound,

						_ => StaffProfileFailure.PersistenceFailure
					});
			}

			var resolution = resolutionResult.Value;
			var now = timeProvider.GetUtcNow();

			await using var transaction =
				await dbcontext.Database.BeginTransactionAsync(
					cancellationToken);

			var tenant = await dbcontext.Tenants
				.FromSqlInterpolated(
					$"""
            SELECT *
            FROM platform.tenants
            WHERE id = {resolution.TenantId}
            FOR UPDATE
            """)
				.SingleOrDefaultAsync(cancellationToken);

			if (tenant is null)
			{
				return StaffProfileResult.Failed(
					StaffProfileFailure.TenantNotFound);
			}

			var tenantAvailable =
				tenant.Status == TenantStatusEnum.Active ||
				(
					tenant.Status == TenantStatusEnum.Trial &&
					tenant.TrialEndsAt.HasValue &&
					tenant.TrialEndsAt.Value > now
				);

			if (!tenantAvailable)
			{
				return StaffProfileResult.Failed(
					StaffProfileFailure.TenantUnavailable);
			}

			var activeInvitationExists =
				await dbcontext.Invitations.AnyAsync(
					x =>
						x.TenantId == resolution.TenantId &&
						x.RoleId == resolution.TargetRoleId &&
						x.Email == email &&
						!x.IsDeleted &&
						(
							x.Status == InvitationStatusEnum.PendingDelivery ||
							x.Status == InvitationStatusEnum.Sent
						),
					cancellationToken);

			if (activeInvitationExists)
			{
				return StaffProfileResult.Failed(
					StaffProfileFailure.ActiveInvitationAlreadyExists);
			}

			var normalizedEmail =
				userManager.NormalizeEmail(email);

			var existingUser =
				await dbcontext.Users.SingleOrDefaultAsync(
					x =>
						x.TenantId == resolution.TenantId &&
						x.NormalizedEmail == normalizedEmail &&
						!x.IsDeleted,
					cancellationToken);

			if (existingUser is not null)
			{
				return StaffProfileResult.Failed(
					StaffProfileFailure.EmailAlreadyAssigned);
			}

			if (phoneNumber is not null &&
				await dbcontext.Users.AnyAsync(
					x =>
						x.PhoneNumber == phoneNumber &&
						!x.IsDeleted,
					cancellationToken))
			{
				return StaffProfileResult.Failed(
					StaffProfileFailure.PhoneAlreadyAssigned);
			}

			if (citizenId is not null &&
				await dbcontext.Users.AnyAsync(
					x =>
						x.TenantId == resolution.TenantId &&
						x.CitizenId == citizenId &&
						!x.IsDeleted,
					cancellationToken))
			{
				return StaffProfileResult.Failed(
					StaffProfileFailure.CitizenIdAlreadyAssigned);
			}

			var temporaryPassword =
				temporaryPasswordGenerator.Generate();

			var targetUserId = Guid.NewGuid();

			var staff = new User
			{
				Id = targetUserId,
				UserName = BuildInternalUserName(
					resolution.TenantId,
					targetUserId),
				Email = email,
				FullName = fullName,
				PhoneNumber = phoneNumber,
				CitizenId = citizenId,
				DateOfBirth = request.DateOfBirth,
				EmployeementContract = request.EmploymentContract,
				BankName = bankName,
				BankAccountNumber = bankAccountNumber,
				MonthlyBaseSalary = request.MonthlyBaseSalary,
				StandardWorkingDays = standardWorkingDays,
				StandardDailySalary = standardDailySalary,
				TenantId = resolution.TenantId,
				Status = UserStatusEnum.Active,
				StaffStatus = StaffStatusEnum.Working,
				EmailConfirmed = true,
				LockoutEnabled = true,
				FirstPasswordSetAt = null,
				CreatedAt = now
			};

			var createUserResult =
				await userManager.CreateAsync(
					staff,
					temporaryPassword);

			if (!createUserResult.Succeeded)
			{
				logger.LogWarning(
					"Không thể tạo tài khoản Staff {Email}: {Errors}",
					email,
					string.Join(
						"; ",
						createUserResult.Errors.Select(
							x => x.Description)));

				return StaffProfileResult.Failed(
					StaffProfileFailure.InvalidRequest);
			}

			dbcontext.UserRoles.Add(
				new UserRole
				{
					Id = Guid.NewGuid(),
					Scope = RoleScopeEnum.Tenant,
					TenantId = resolution.TenantId,
					UserId = staff.Id,
					RoleId = resolution.TargetRoleId,
					GrantedByUserId = resolution.ActorId,
					GrantedAt = now
				});

			// Chỉ dùng để lưu audit invitation.
			// Không dùng token để kích hoạt tài khoản.
			var generatedToken = tokenService.Generate();

			var invitation = new Invitation
			{
				Id = Guid.NewGuid(),
				TenantId = resolution.TenantId,
				RoleId = resolution.TargetRoleId,
				TargetUserId = staff.Id,
				CreatedBy = resolution.ActorId,
				Email = email,
				TokenHash = generatedToken.Hash,
				Status = InvitationStatusEnum.PendingDelivery,
				CreatedAt = now,
				ExpiresAt = DateTimeOffset.MaxValue
			};

			dbcontext.Invitations.Add(invitation);

			try
			{
				await dbcontext.SaveChangesAsync(cancellationToken);
				await transaction.CommitAsync(cancellationToken);
			}
			catch (DbUpdateException exception)
			{
				logger.LogWarning(
					exception,
					"Không thể tạo Staff do lỗi concurrency. TenantId={TenantId}",
					resolution.TenantId);

				return StaffProfileResult.Failed(
					StaffProfileFailure.ConcurrencyConflict);
			}

			var emailMessage =
				new InvitationEmailMessage(
					RecipientEmail: email,
					RecipientName: fullName,
					TenantName: tenant.LegalName,
					TenantSlug: tenant.Slug,
					RecipientType: InvitationRecipientType.Staff,
					RawToken: string.Empty,
					TokenExpiresAt: DateTimeOffset.MaxValue,
					TemporaryPassword: temporaryPassword);

			await deliveryService.DeliverAsync(
				invitation,
				emailMessage,
				CancellationToken.None);

			return StaffProfileResult.Success(
				new StaffProfileResponse(
					invitation.Id,
					staff.Id,
					resolution.TenantId,
					email,
					fullName,
					staff.Status,
					staff.StaffStatus!.Value,
					staff.MonthlyBaseSalary!.Value,
					staff.StandardWorkingDays!.Value,
					staff.StandardDailySalary!.Value,
					invitation.Status,
					invitation.EmailSentAt,
					RequiresPasswordChange: true));
		}

		public async Task<ResendStaffInvitationEmailResult> 
			ResendStaffInvitationEmailAsync(
				Guid staffId,
				CancellationToken cancellationToken = default)
		{
			var resolutionResult =
				await targetResolver.ResolveAsync(
					AccountInvitationOperation.ManagerToStaff,
					routeTenantId: null,
					cancellationToken);

			if (!resolutionResult.IsSuccess ||
				resolutionResult.Value is null)
			{
				return ResendStaffInvitationEmailResult.Failed(
					MapStaffResendResolutionFailure(
						resolutionResult.Failure));
			}

			var resolution = resolutionResult.Value;
			var now = timeProvider.GetUtcNow();

			await using var transaction =
				await dbcontext.Database.BeginTransactionAsync(
					cancellationToken);

			var tenant =
				await dbcontext.Tenants
					.FromSqlInterpolated(
						$"""
                SELECT *
                FROM platform.tenants
                WHERE id = {resolution.TenantId}
                FOR UPDATE
                """)
					.SingleOrDefaultAsync(cancellationToken);

			if (tenant is null)
			{
				return ResendStaffInvitationEmailResult.Failed(
					ResendStaffInvitationEmailFailure.TenantNotFound);
			}

			var tenantAvailable =
				tenant.Status == TenantStatusEnum.Active ||
				(
					tenant.Status == TenantStatusEnum.Trial &&
					tenant.TrialEndsAt.HasValue &&
					tenant.TrialEndsAt.Value > now
				);

			if (!tenantAvailable)
			{
				return ResendStaffInvitationEmailResult.Failed(
					ResendStaffInvitationEmailFailure.TenantUnavailable);
			}

			var staffAssignment =
				await dbcontext.UserRoles
					.Include(x => x.User)
					.Include(x => x.Role)
					.SingleOrDefaultAsync(
						x =>
							x.Scope == RoleScopeEnum.Tenant &&
							x.TenantId == resolution.TenantId &&
							x.UserId == staffId &&
							x.RevokedAt == null &&
							x.Role.Scope == RoleScopeEnum.Tenant &&
							x.Role.TenantId == resolution.TenantId &&
							x.Role.Id == resolution.TargetRoleId &&
							x.Role.Code == DbInitializer.StaffRoleCode &&
							!x.Role.IsDeleted &&
							!x.User.IsDeleted,
						cancellationToken);

			if (staffAssignment is null)
			{
				return ResendStaffInvitationEmailResult.Failed(
					ResendStaffInvitationEmailFailure.StaffNotFound);
			}

			var staff = staffAssignment.User;

			if (staff.Status != UserStatusEnum.Active)
			{
				return ResendStaffInvitationEmailResult.Failed(
					ResendStaffInvitationEmailFailure.StaffNotFound);
			}

			if (staff.StaffStatus != StaffStatusEnum.Working)
			{
				return ResendStaffInvitationEmailResult.Failed(
					ResendStaffInvitationEmailFailure.StaffNotWorking);
			}

			if (staff.FirstPasswordSetAt.HasValue)
			{
				return ResendStaffInvitationEmailResult.Failed(
					ResendStaffInvitationEmailFailure.StaffAlreadyActivated);
			}

			var invitation =
				await dbcontext.Invitations
					.SingleOrDefaultAsync(
						x =>
							x.TenantId == resolution.TenantId &&
							x.RoleId == resolution.TargetRoleId &&
							x.TargetUserId == staff.Id &&
							!x.IsDeleted &&
							x.RevokedAt == null &&
							(
								x.Status == InvitationStatusEnum.PendingDelivery ||
								x.Status == InvitationStatusEnum.Sent
							),
						cancellationToken);

			if (invitation is null)
			{
				return ResendStaffInvitationEmailResult.Failed(
					ResendStaffInvitationEmailFailure.InvitationNotFound);
			}

			var temporaryPassword =
				temporaryPasswordGenerator.Generate();

			try
			{
				var resetToken =
					await userManager.GeneratePasswordResetTokenAsync(
						staff);

				var resetResult =
					await userManager.ResetPasswordAsync(
						staff,
						resetToken,
						temporaryPassword);

				if (!resetResult.Succeeded)
				{
					logger.LogWarning(
						"Không thể reset mật khẩu tạm cho Staff {UserId}: {Errors}",
						staff.Id,
						string.Join(
							"; ",
							resetResult.Errors.Select(
								x => x.Description)));

					await transaction.RollbackAsync(
						CancellationToken.None);

					return ResendStaffInvitationEmailResult.Failed(
						ResendStaffInvitationEmailFailure.PasswordResetFailed);
				}

				staff.FirstPasswordSetAt = null;
				staff.UpdatedAt = now;

				await dbcontext.SaveChangesAsync(
					cancellationToken);

				await transaction.CommitAsync(
					cancellationToken);
			}
			catch (DbUpdateException exception)
			{
				logger.LogWarning(
					exception,
					"Không thể gửi lại email Staff do lỗi concurrency. " +
					"TenantId={TenantId}, StaffId={StaffId}",
					resolution.TenantId,
					staff.Id);

				await transaction.RollbackAsync(
					CancellationToken.None);

				return ResendStaffInvitationEmailResult.Failed(
					ResendStaffInvitationEmailFailure.ConcurrencyConflict);
			}
			catch
			{
				await transaction.RollbackAsync(
					CancellationToken.None);
				throw;
			}

			var emailMessage =
				new InvitationEmailMessage(
					RecipientEmail: staff.Email!,
					RecipientName: staff.FullName,
					TenantName: tenant.LegalName,
					TenantSlug: tenant.Slug,
					RecipientType: InvitationRecipientType.Staff,

					// Credentials-first không dùng token.
					RawToken: string.Empty,

					TokenExpiresAt: invitation.ExpiresAt,
					TemporaryPassword: temporaryPassword);

			await deliveryService.DeliverAsync(
				invitation,
				emailMessage,
				CancellationToken.None);

			return ResendStaffInvitationEmailResult.Success(
				new ResendStaffInvitationEmailResponse(
					invitation.Id,
					staff.Id,
					resolution.TenantId,
					staff.Email!,
					staff.FullName,
					invitation.Status,
					invitation.EmailSentAt,
					invitation.EmailSendAttemptCount,
					RequiresPasswordChange: true));
		}

		private static ManagerProfileFailure MapResolutionFailure(
			CreateAccountInvitationFailure failure)
		{
			return failure switch
			{
				CreateAccountInvitationFailure.InvalidIdentity =>
					ManagerProfileFailure.InvalidIdentity,

				CreateAccountInvitationFailure.ActorNotAllowed =>
					ManagerProfileFailure.ActorNotAllowed,

				CreateAccountInvitationFailure.TenantNotFound =>
					ManagerProfileFailure.TenantNotFound,

				CreateAccountInvitationFailure.TenantUnavailable =>
					ManagerProfileFailure.TenantUnavailable,

				CreateAccountInvitationFailure.TargetRoleNotFound =>
					ManagerProfileFailure.TargetRoleNotFound,

				_ => ManagerProfileFailure.PersistenceFailure
			};
		}

		private static ResendManagerInvitationEmailFailure 
			MapResendResolutionFailure(
		CreateAccountInvitationFailure failure)
		{
			return failure switch
			{
				CreateAccountInvitationFailure.InvalidIdentity =>
					ResendManagerInvitationEmailFailure.InvalidIdentity,

				CreateAccountInvitationFailure.ActorNotAllowed =>
					ResendManagerInvitationEmailFailure.ActorNotAllowed,

				CreateAccountInvitationFailure.TenantNotFound =>
					ResendManagerInvitationEmailFailure.TenantNotFound,

				CreateAccountInvitationFailure.TenantUnavailable =>
					ResendManagerInvitationEmailFailure.TenantUnavailable,

				CreateAccountInvitationFailure.TargetRoleNotFound =>
					ResendManagerInvitationEmailFailure.TargetRoleNotFound,

				_ =>
					ResendManagerInvitationEmailFailure.PersistenceFailure
			};
		}

		private Task<bool> HasActiveTenantRoleAsync(
			Guid tenantId,
			string roleCode,
			CancellationToken cancellationToken)
		{
			return dbcontext.UserRoles
				.AsNoTracking()
				.AnyAsync(
					x =>
						x.Scope == RoleScopeEnum.Tenant &&
						x.TenantId == tenantId &&
						x.RevokedAt == null &&
						x.Role.Scope == RoleScopeEnum.Tenant &&
						x.Role.TenantId == tenantId &&
						x.Role.Code == roleCode &&
						!x.Role.IsDeleted &&
						x.User.TenantId == tenantId &&
						!x.User.IsDeleted &&
						x.User.Status == UserStatusEnum.Active,
					cancellationToken);
		}

		private static string BuildInternalUserName(
			Guid? tenantId,
			Guid userId)
		{
			var scope = tenantId.HasValue
				? $"tenant-{tenantId.Value:N}"
				: "platform";

			return $"{scope}-{userId:N}";
		}

		private static ResendStaffInvitationEmailFailure
			MapStaffResendResolutionFailure(
				CreateAccountInvitationFailure failure)
		{
			return failure switch
			{
				CreateAccountInvitationFailure.InvalidIdentity =>
					ResendStaffInvitationEmailFailure.InvalidIdentity,

				CreateAccountInvitationFailure.ActorNotAllowed =>
					ResendStaffInvitationEmailFailure.ActorNotAllowed,

				CreateAccountInvitationFailure.TenantNotFound =>
					ResendStaffInvitationEmailFailure.TenantNotFound,

				CreateAccountInvitationFailure.TenantUnavailable =>
					ResendStaffInvitationEmailFailure.TenantUnavailable,

				CreateAccountInvitationFailure.TargetRoleNotFound =>
					ResendStaffInvitationEmailFailure.TargetRoleNotFound,

				_ =>
					ResendStaffInvitationEmailFailure.PersistenceFailure
			};
		}
	}
}
