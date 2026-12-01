using EzCondo.BackEndServer.Contracts.Apartments;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text.Json;

namespace EzCondo.BackEndServer.Services.Apartments
{
	public sealed class ApartmentUpdateService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor)
		: IApartmentUpdateService
	{
		public async Task<UpdateApartmentResult> UpdateAsync(
			Guid ApartmentId, 
			UpdateApartmentRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if(!TryGetTenantIdentity(
				out var userId,
				out var tenantId))
			{
				return UpdateApartmentResult.Failed(
					UpdateApartmentFailure.InvalidIdentity);
			}

			var activeUser = await dbcontext.Users
				.AsNoTracking()
				.AnyAsync(x =>
					x.Id == userId &&
					x.TenantId == tenantId &&
					!x.IsDeleted &&
					x.Status == UserStatusEnum.Active,
				cancellationToken);

			if (!activeUser)
			{
				return UpdateApartmentResult.Failed(
					UpdateApartmentFailure.InvalidIdentity);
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
				return UpdateApartmentResult.Failed(
					UpdateApartmentFailure.TenantNotOperational);
			}

			var apartment = await dbcontext.Apartments
				.SingleOrDefaultAsync(x =>
					x.Id == ApartmentId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
				cancellationToken);

			if(apartment is null)
			{
				return UpdateApartmentResult.Failed(
					UpdateApartmentFailure.ApartmentNotFound);
			}

			if(apartment.UpdatedAt != request.ExpectedUpdatedAt)
			{
				return UpdateApartmentResult.Failed(
					UpdateApartmentFailure.ConcurrencyConflict);
			}

			var beforeValues = CreateSnapshot(apartment);

			var changedFields = new HashSet<string>(StringComparer.Ordinal);

			if (request.ClearBuildingBlock)
			{
				if(apartment.BuildingBlock is not null)
				{
					apartment.BuildingBlock = null;
					changedFields.Add(nameof(apartment.BuildingBlock));
				}
			}
			else if(request.BuildingBlock is not null)
			{
				var buildingBlock = request.BuildingBlock.Trim();

				if(buildingBlock.Length == 0)
				{
					return UpdateApartmentResult.Failed(
						UpdateApartmentFailure.InvalidRequest);
				}

				if(!string.Equals(
					apartment.BuildingBlock,
					buildingBlock,
					StringComparison.Ordinal))
				{
					apartment.BuildingBlock = buildingBlock;
					changedFields.Add(nameof(apartment.BuildingBlock));
				}
			}

			if (request.ClearFloor)
			{
				if(apartment.Floor is not null)
				{
					apartment.Floor = null;
					changedFields.Add(nameof(apartment.Floor));
				}
			}
			else if(request.Floor.HasValue &&
				apartment.Floor != request.Floor.Value)
			{
				apartment.Floor = request.Floor.Value;
				changedFields.Add(nameof(apartment.Floor));
			}

			if (request.ClearInternalNote)
			{
				if(apartment.InternalNote is not null)
				{
					apartment.InternalNote = null;
					changedFields.Add(nameof(apartment.InternalNote));
				}
			}
			else if(request.InternalNote is not null)
			{
				var note = request.InternalNote.Trim();

				if(note.Length == 0)
				{
					return UpdateApartmentResult.Failed(
						UpdateApartmentFailure.InvalidRequest);
				}

				if(!string.Equals(
					apartment.InternalNote,
					note,
					StringComparison.Ordinal))
				{
					apartment.InternalNote = note;
					changedFields.Add(nameof(apartment.InternalNote));
				}
			}

			if(changedFields.Count == 0)
			{
				return UpdateApartmentResult.Failed(
					UpdateApartmentFailure.InvalidRequest);
			}

			var afterValues = CreateSnapshot(apartment);

			if (string.IsNullOrWhiteSpace(request.Reason) ||
				request.Reason.Trim().Length < 5 ||
				request.Reason.Trim().Length > 500)
			{
				return UpdateApartmentResult.Failed(
					UpdateApartmentFailure.InvalidRequest);
			}

			dbcontext.ApartmentEditHistories.Add(
				new ApartmentEditHistory
				{
					Id = Guid.NewGuid(),
					TenantId = tenantId,
					ApartmentId = apartment.Id,
					EditedByStaff = userId,
					Reason = request.Reason.Trim(),
					ChangedFieldsJson = JsonSerializer.Serialize(
						changedFields.OrderBy(
							x => x, StringComparer.Ordinal)),
					BeforeValuesJson = JsonSerializer.Serialize(beforeValues),
					AfterValuesJson = JsonSerializer.Serialize(afterValues)
				});

			try
			{
				await dbcontext.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException)
			{
				return UpdateApartmentResult.Failed(
					UpdateApartmentFailure.ConcurrencyConflict);
			}

			var currentResident = apartment.ApartmentRenter is null
				? null
				: await dbcontext.Users
					.AsNoTracking()
					.Where(x =>
						x.Id == apartment.ApartmentRenter.Value &&
						x.TenantId == tenantId &&
						!x.IsDeleted)
					.Select(x => new ApartmentResidentSummaryResponse(
						x.Id,
						x.FullName,
						x.Email,
						x.PhoneNumber))
					.SingleOrDefaultAsync(cancellationToken);

			var response = new ApartmentUpdateResponse(
				apartment.Id,
				apartment.TenantId,
				apartment.ApartmentNo,
				apartment.AreaM2,
				apartment.Bedroom,
				apartment.BuildingBlock,
				apartment.Floor,
				apartment.InternalNote,
				apartment.ApartmentRenter,
				currentResident,
				apartment.OccupancyStatus,
				apartment.CreatedAt,
				apartment.UpdatedAt);

			return UpdateApartmentResult.Success(response);
		}

		private static object CreateSnapshot(Apartment apartment)
		{
			return new
			{
				apartment.Id,
				apartment.ApartmentNo,
				apartment.AreaM2,
				apartment.Bedroom,
				apartment.BuildingBlock,
				apartment.Floor,
				apartment.InternalNote,
				apartment.ApartmentRenter
			};
		}

		private bool TryGetTenantIdentity(
			out Guid userId,
			out Guid tenantId)
		{
			userId = Guid.Empty;
			tenantId = Guid.Empty;

			var principal = httpContextAccessor.HttpContext?.User;

			return
				Guid.TryParse(principal?.FindFirstValue(AppClaimTypes.Subject),
					out userId) &&
				Guid.TryParse(principal?.FindFirstValue(AppClaimTypes.TenantId),
					out tenantId);
		}
	}
}
