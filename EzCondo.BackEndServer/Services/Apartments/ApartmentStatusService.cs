using EzCondo.BackEndServer.Contracts.Apartments;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace EzCondo.BackEndServer.Services.Apartments
{
	public sealed class ApartmentStatusService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor,
		TimeProvider timeProvider)
		: IApartmentStatusService
	{
		public async Task<UpdateApartmentStatusResult> UpdateAsync(
			Guid apartmentId, 
			UpdateApartmentStatusRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if(!TryGetIdentity(
				out var userId,
				out var tenantId))
			{
				return UpdateApartmentStatusResult.Failed(
					UpdateApartmentStatusFailure.InvalidIdentity);
			}

			if (!Enum.IsDefined<ApartmentOccupancyStatusEnum>(request.Status))
			{
				return UpdateApartmentStatusResult.Failed(
					UpdateApartmentStatusFailure.InvalidRequest);
			}

			if (request.Status is
				ApartmentOccupancyStatusEnum.Contracted or
				ApartmentOccupancyStatusEnum.ResidentAssigned)
			{
				return UpdateApartmentStatusResult.Failed(
					UpdateApartmentStatusFailure.ContractedOrResidentAssignedMustBeSetByWorkflow);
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
				return UpdateApartmentStatusResult.Failed(
					UpdateApartmentStatusFailure.InvalidIdentity);
			}

			var tenantOperational = await dbcontext.Tenants
				.AsNoTracking()
				.AnyAsync(
					x =>
						x.Id == tenantId &&
						(
							x.Status == TenantStatusEnum.Trial ||
							x.Status == TenantStatusEnum.Active
						),
					cancellationToken);

			if (!tenantOperational)
			{
				return UpdateApartmentStatusResult.Failed(
					UpdateApartmentStatusFailure.TenantNotOperational);
			}

			var apartment = await dbcontext.Apartments
				.SingleOrDefaultAsync(x =>
					x.Id == apartmentId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
					cancellationToken);

			if(apartment is null)
			{
				return UpdateApartmentStatusResult.Failed(
					UpdateApartmentStatusFailure.ApartmentNotFound);
			}

			if(apartment.UpdatedAt != request.ExpectedUpdatedAt)
			{
				return UpdateApartmentStatusResult.Failed(
					UpdateApartmentStatusFailure.ConcurrencyConflict);
			}

			var now = timeProvider.GetUtcNow();

			var hasActiveContract = await dbcontext.Contracts
				.AnyAsync(x =>
					x.TenantId == tenantId &&
					x.ApartmentId == apartmentId &&
					!x.IsDeleted &&
					x.EndsAt > now,
				cancellationToken);

			if(apartment.ApartmentRenter.HasValue ||
				hasActiveContract)
			{
				return UpdateApartmentStatusResult.Failed(
					UpdateApartmentStatusFailure.ApartmentHasResident);
			}

			if (string.IsNullOrWhiteSpace(request.Reason) ||
				request.Reason.Trim().Length < 5 ||
				request.Reason.Trim().Length > 500)
			{
				return UpdateApartmentStatusResult.Failed(
					UpdateApartmentStatusFailure.InvalidRequest);
			}

			if (apartment.OccupancyStatus == request.Status)
			{
				return UpdateApartmentStatusResult.Failed(
					UpdateApartmentStatusFailure.InvalidRequest);
			}

			var beforeValues = JsonSerializer.Serialize(new
			{
				apartment.OccupancyStatus
			});

			apartment.OccupancyStatus = request.Status;

			var afterValues = JsonSerializer.Serialize(new
			{
				apartment.OccupancyStatus
			});

			dbcontext.ApartmentEditHistories.Add(
				new ApartmentEditHistory
				{
					Id = Guid.NewGuid(),
					TenantId = tenantId,
					ApartmentId = apartment.Id,
					EditedByStaff = userId,
					Reason = request.Reason.Trim(),
					ChangedFieldsJson = JsonSerializer.Serialize(
						new[] { nameof(apartment.OccupancyStatus) }),
					BeforeValuesJson = beforeValues,
					AfterValuesJson = afterValues
				});

			await dbcontext.SaveChangesAsync(cancellationToken);

			return UpdateApartmentStatusResult.Success(
				new ApartmentStatusResponse(
					apartment.Id,
					apartment.TenantId,
					apartment.OccupancyStatus,
					apartment.UpdatedAt));
		}

		private bool TryGetIdentity(
		out Guid userId,
		out Guid tenantId)
		{
			userId = Guid.Empty;
			tenantId = Guid.Empty;

			var principal = httpContextAccessor.HttpContext?.User;

			return Guid.TryParse(
					   principal?.FindFirstValue(AppClaimTypes.Subject),
					   out userId)
				&& Guid.TryParse(
					   principal?.FindFirstValue(AppClaimTypes.TenantId),
					   out tenantId);
		}
	}
}
