using EzCondo.BackEndServer.Contracts.AccountInvitations;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaIdentity;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Email;
using EzCondo.BackEndServer.Infrastructure.Invitations;
using EzCondo.BackEndServer.Services.Staff;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EzCondo.BackEndServer.Services.AccountInvitations
{
	public sealed class AccountInvitationWorkflowService(
		ApplicationDbContext dbcontext,
		UserManager<User> userManager,
		IInvitationTokenService tokenService,
		IInvitationTargetResolver targetResolver,
		IInvitationDeliveryService deliveryService,
		TimeProvider timeProvider,
		ILogger<AccountInvitationWorkflowService> logger)
		: IAccountInvitationWorkflowService
	{
		private static readonly TimeSpan InvitationLifeTime = TimeSpan.FromHours(48);

		public async Task<CreateAccountInvitationResult> CreateAsync(
			AccountInvitationOperation operation, 
			Guid? routeTenantId, 
			CreateAccountInvitationRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			var resolutionResult = await targetResolver.ResolveAsync(
				operation,
				routeTenantId,
				cancellationToken);

			if(!resolutionResult.IsSuccess ||
				resolutionResult.Value is null)
			{
				return CreateAccountInvitationResult.Failed(
					resolutionResult.Failure);
			}

			var resolution = resolutionResult.Value;

			var rawEmail = request.Email?.Trim().ToLowerInvariant();

			var rawFullName = request.FullName?.Trim();

			if(string.IsNullOrWhiteSpace(rawEmail) ||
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

			if(string.IsNullOrWhiteSpace(email) ||
				string.IsNullOrWhiteSpace(fullName))
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.InvalidOperation);
			}

			if(resolution.RequiresApartmentAndContract &&
				(!request.ApartmentId.HasValue ||
				!request.ContractId.HasValue))
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.ResidentBindingRequired);
			}

			if(!resolution.RequiresApartmentAndContract &&
				(request.ApartmentId.HasValue ||
				request.ContractId.HasValue))
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.InvalidOperation);
			}

			if((request.BankName is null) !=
				(request.BankAccountNumber is null))
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.InvalidOperation);
			}

			var isStaffTarget = string.Equals(
				resolution.TargetRoleCode,
				DbInitializer.StaffRoleCode,
				StringComparison.OrdinalIgnoreCase);

			decimal? monthlyBaseSalary = null;
			int? standardWorkingDays = null;
			decimal? standardDailySalary = null;

			if (isStaffTarget)
			{
				standardWorkingDays = StaffSalaryCalculator.StandardWorkingDays;

				if (!request.MonthlyBaseSalary.HasValue ||
					request.MonthlyBaseSalary.Value <= 0)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.InvalidOperation);
				}

				monthlyBaseSalary = request.MonthlyBaseSalary.Value;

				standardDailySalary =
					StaffSalaryCalculator.CalculateStandardDailySalary(
						monthlyBaseSalary.Value);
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

			if(tenant is null)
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

			var activeInvitationExists = await dbcontext.Invitations
				.AnyAsync(x =>
					x.TenantId == resolution.TenantId &&
					x.RoleId == resolution.TargetRoleId &&
					!x.IsDeleted &&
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

			Apartment? apartment = null;
			Contract? contract = null;

			if (resolution.RequiresApartmentAndContract)
			{
				apartment = await dbcontext.Apartments
					.FromSqlInterpolated(
						$"""
						SELECT *
						FROM tenant.apartments
						WHERE id = {request.ApartmentId!.Value}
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

				var activeApartmentInvitationExists =
					await dbcontext.Invitations.AnyAsync(
						x =>
							x.TenantId == resolution.TenantId &&
							x.ApartmentId == apartment.Id &&
							!x.IsDeleted &&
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

				if(apartment.OccupancyStatus !=
						ApartmentOccupancyStatusEnum.Occupied)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.ApartmentNotOccupied);
				}

				if (apartment.ApartmentRenter.HasValue)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.ApartmentAlreadyHasResident);
				}

				contract = await dbcontext.Contracts
					.FromSqlInterpolated(
						$"""
						SELECT *
						FROM tenant.contracts
						WHERE id = {request.ContractId!.Value}
							AND tenant_id = {resolution.TenantId}
							AND apartment_id = {request.ApartmentId!.Value}
							AND is_deleted = false
						FOR UPDATE
						""")
					.SingleOrDefaultAsync(cancellationToken);
						
				if(contract is null)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.ContractNotFound);
				}

				if(contract.ApartmentId != request.ApartmentId.Value)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.ContractApartmentMismatch);
				}

				if(contract.StartsAt > now ||
					contract.EndsAt <= now)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.ContractNotActive);
				}

				if (contract.ResidentId.HasValue)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.ContractAlreadyAssigned);
				}
			}

			var targetUser = await userManager.FindByEmailAsync(email);

			if(targetUser is not null)
			{
				var reusable =
					targetUser.TenantId == resolution.TenantId &&
					!targetUser.IsDeleted &&
					targetUser.Status == UserStatusEnum.Inviting &&
					!await userManager.HasPasswordAsync(targetUser) &&
					!await dbcontext.UserRoles.AnyAsync(x =>
						x.UserId == targetUser.Id &&
						x.RevokedAt == null,
					cancellationToken);

				if (!reusable)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.EmailAlreadyAssigned);
				}

				var targetHasInvitation =
					await dbcontext.Invitations
						.AnyAsync(x =>
							x.TargetUserId == targetUser.Id &&
							!x.IsDeleted &&
							(
								x.Status == InvitationStatusEnum.PendingDelivery ||
								x.Status == InvitationStatusEnum.Sent
							),
						cancellationToken);

				if (targetHasInvitation)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.ActiveInvitationAlreadyExists);
				}

				targetUser.FullName = fullName;
				targetUser.CitizenId = citizenId;
				targetUser.PhoneNumber = phoneNumber;
				targetUser.DateOfBirth = request.DateOfBirth;
				targetUser.EmployeementContract = request.EmploymentContract;
				targetUser.BankName = request.BankName;
				targetUser.BankAccountNumber = request.BankAccountNumber;
				targetUser.MonthlyBaseSalary = monthlyBaseSalary;
				targetUser.StandardWorkingDays = standardWorkingDays;
				targetUser.StandardDailySalary = standardDailySalary;

				var updateResult = await userManager.UpdateAsync(targetUser);

				if (!updateResult.Succeeded)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.EmailAlreadyAssigned);
				}
			}
			else
			{
				targetUser = new User
				{
					Id = Guid.NewGuid(),
					UserName = email,
					Email = email,
					FullName = fullName,
					CitizenId = citizenId,
					PhoneNumber = phoneNumber,
					DateOfBirth = request.DateOfBirth,
					EmployeementContract = request.EmploymentContract,
					BankName = request.BankName,
					BankAccountNumber = request.BankAccountNumber,
					TenantId = resolution.TenantId,
					Status = UserStatusEnum.Inviting,
					EmailConfirmed = false,
					LockoutEnabled = true,
					MonthlyBaseSalary = monthlyBaseSalary,
					StandardWorkingDays = standardWorkingDays,
					StandardDailySalary = standardDailySalary,
					CreatedAt = now
				};

				var createResult = await userManager.CreateAsync(targetUser);

				if (!createResult.Succeeded)
				{
					return CreateAccountInvitationResult.Failed(
						CreateAccountInvitationFailure.EmailAlreadyAssigned);
				}
			}

			if(phoneNumber is not null &&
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

			if(resolution.TargetRoleCode ==
					DbInitializer.TenantAdminRoleCode &&
				await dbcontext.UserRoles.AnyAsync(
					x =>
						x.TenantId == resolution.TenantId &&
						x.RoleId == resolution.TargetRoleId &&
						x.RevokedAt == null,
					cancellationToken))
			{
				return CreateAccountInvitationResult.Failed(
					CreateAccountInvitationFailure.TargetUserAlreadyActive);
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
				ExpiresAt = now.Add(InvitationLifeTime),
				ApartmentId = apartment?.Id,
				ContractId = contract?.Id
			};

			dbcontext.Invitations.Add(invitation);

			try
			{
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

			var emailMessage = new InvitationEmailMessage(
				RecipientEmail: email,
				RecipientName: targetUser.FullName,
				TenantName: tenant.LegalName,
				TenantSlug: tenant.Slug,
				RecipientType: resolution.RecipientType,
				RawToken: generatedToken.Value,
				TokenExpiresAt: invitation.ExpiresAt);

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
	}
}
