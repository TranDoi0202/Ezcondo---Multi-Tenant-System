using EzCondo.BackEndServer.Contracts.TenantInvoices;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public sealed class TenantInvoiceDraftUpdateService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpAccessor,
		TimeProvider timeProvider)
		: ITenantInvoiceDraftUpdateService
	{
		private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

		public async Task<UpdateTenantInvoiceDraftResult> UpdateAsync(
			Guid invoiceId, 
			UpdateTenantInvoiceDraftRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if (!TryGetIdentity(out var userId, out var tenantId))
			{
				return UpdateTenantInvoiceDraftResult.Failed(
					UpdateTenantInvoiceDraftFailure.InvalidIdentity);
			}

			var isStaff = await IsActiveStaffAsync(
				userId,
				tenantId,
				cancellationToken);

			if (!isStaff)
			{
				return UpdateTenantInvoiceDraftResult.Failed(
					UpdateTenantInvoiceDraftFailure.StaffRequired);
			}

			var tenantStatus = await dbcontext.Tenants
				.AsNoTracking()
				.Where(x => x.Id == tenantId)
				.Select(x => (TenantStatusEnum?)x.Status)
				.SingleOrDefaultAsync(cancellationToken);

			if(tenantStatus is null)
			{
				return UpdateTenantInvoiceDraftResult.Failed(
					UpdateTenantInvoiceDraftFailure.InvalidIdentity);
			}

			if(tenantStatus is TenantStatusEnum.Suspended
				or TenantStatusEnum.Expired
				or TenantStatusEnum.Closed)
			{
				return UpdateTenantInvoiceDraftResult.Failed(
					UpdateTenantInvoiceDraftFailure.TenantNotOperational);
			}

			var hasChanges =
				request.PaymentDeadlineAt.HasValue ||
				request.Note is not null ||
				request.ClearNote ||
				request.Lines is { Count: > 0 };

			if(!hasChanges ||
				string.IsNullOrWhiteSpace(request.Reason) ||
				request.ExpectedUpdatedAt is null)
			{
				return UpdateTenantInvoiceDraftResult.Failed(
					UpdateTenantInvoiceDraftFailure.InvalidRequest);
			}

			var invoice = await dbcontext.Invoices
				.Include(x => x.Apartment)
				.Include(x => x.InvoiceDetails)
				.ThenInclude(x => x.TenantService)
				.SingleOrDefaultAsync(
					x =>
						x.Id == invoiceId &&
						x.TenantId == tenantId &&
						!x.IsDeleted,
					cancellationToken);

			if(invoice is null)
			{
				return UpdateTenantInvoiceDraftResult.Failed(
					UpdateTenantInvoiceDraftFailure.InvoiceNotFound);
			}

			if(invoice.Status != TenantInvoiceStatus.Draft)
			{
				return UpdateTenantInvoiceDraftResult.Failed(
					UpdateTenantInvoiceDraftFailure.InvoiceNotDraft);
			}

			if(invoice.UpdatedAt != request.ExpectedUpdatedAt)
			{
				return UpdateTenantInvoiceDraftResult.Failed(
					UpdateTenantInvoiceDraftFailure.ConcurrencyConflict);
			}

			var beforeValues = CreateSnapshot(invoice);

			var changedFields = new HashSet<string>(StringComparer.Ordinal);

			if (request.PaymentDeadlineAt.HasValue)
			{
				var deadline = request.PaymentDeadlineAt.Value.ToUniversalTime();

				if(deadline <= timeProvider.GetUtcNow())
				{
					return UpdateTenantInvoiceDraftResult.Failed(
						UpdateTenantInvoiceDraftFailure.InvalidDeadline);
				}

				if (invoice.PaymentDeadlineAt != deadline)
				{
					invoice.PaymentDeadlineAt = deadline;
					changedFields.Add(nameof(invoice.PaymentDeadlineAt));
				}
			}

			if (request.ClearNote)
			{
				if (invoice.Note is not null)
				{
					invoice.Note = null;
					changedFields.Add(nameof(invoice.Note));
				}
			}
			else if(request.Note is not null)
			{
				var normalizedNote = NormalizeNote(request.Note);

				if (!string.Equals(invoice.Note, normalizedNote, StringComparison.Ordinal))
				{
					invoice.Note = normalizedNote;
					changedFields.Add(nameof(invoice.Note));
				}
			}

			if(request.Lines is not null)
			{
				var duplicateDetailIds = request.Lines
					.GroupBy(x => x.DetailId)
					.Any(x => x.Count() > 1);

				if (duplicateDetailIds)
				{
					return UpdateTenantInvoiceDraftResult.Failed(
						UpdateTenantInvoiceDraftFailure.InvalidRequest);
				}

				foreach(var lineRequest in request.Lines)
				{
					var detail = invoice.InvoiceDetails
						.SingleOrDefault(x => x.Id == lineRequest.DetailId);

					if(detail is null)
					{
						return UpdateTenantInvoiceDraftResult.Failed(
							UpdateTenantInvoiceDraftFailure.DetailNotFound);
					}

					if (lineRequest.Quantity.HasValue)
					{
						if(lineRequest.Quantity.Value <= 0)
						{
							return UpdateTenantInvoiceDraftResult.Failed(
								UpdateTenantInvoiceDraftFailure.InvalidQuantity);
						}

						var quantity = decimal.Round(
							lineRequest.Quantity.Value,
							3,
							MidpointRounding.AwayFromZero);

						var amount = decimal.Round(
							quantity * detail.UnitPrice,
							2,
							MidpointRounding.AwayFromZero);

						if (detail.Quantity != quantity)
						{
							detail.Quantity = quantity;
							changedFields.Add($"Details[{detail.Id}].Quantity");
						}

						if (detail.Amount != amount)
						{
							detail.Amount = amount;
							changedFields.Add($"Details[{detail.Id}].Amount");
						}
					}

					if(lineRequest.Description is not null)
					{
						var normalizedDescription = NormalizeDescription(lineRequest.Description);

						if (!string.Equals(
							detail.Description,
							normalizedDescription,
							StringComparison.Ordinal))
						{
							detail.Description = normalizedDescription;
							changedFields.Add($"Details[{detail.Id}].Description");
						}
					}
				}
			}

			var totalAmount = decimal.Round(
				invoice.InvoiceDetails.Sum(x => x.Amount),
				2,
				MidpointRounding.AwayFromZero);

			if (invoice.TotalAmount != totalAmount)
			{
				invoice.TotalAmount = totalAmount;
				changedFields.Add(nameof(invoice.TotalAmount));
			}

			if (changedFields.Count == 0)
			{
				return UpdateTenantInvoiceDraftResult.Failed(
					UpdateTenantInvoiceDraftFailure.InvalidRequest);
			}

			invoice.UpdatedByStaff = userId;

			var afterValues = CreateSnapshot(invoice);

			dbcontext.InvoiceEditHistories.Add(
				new InvoiceEditHistory
				{
					Id = Guid.NewGuid(),
					TenantId = tenantId,
					InvoiceId = invoice.Id,
					EditedByStaff = userId,
					Reason = request.Reason.Trim(),
					ChangedFieldsJson = JsonSerializer.Serialize(
						changedFields.OrderBy(x => x, StringComparer.Ordinal)),
					BeforeValuesJson = JsonSerializer.Serialize(beforeValues),
					AfterValuesJson = JsonSerializer.Serialize(afterValues)
				});

			try
			{
				await dbcontext.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException)
			{
				return UpdateTenantInvoiceDraftResult.Failed(
					UpdateTenantInvoiceDraftFailure.ConcurrencyConflict);
			}

			var response = new TenantInvoiceDraftResponse(
				invoice.Id,
				invoice.TenantId,
				invoice.ApartmentId,
				invoice.Apartment.ApartmentNo,
				invoice.InvoiceNo,
				DateOnly.FromDateTime(
					invoice.BillingPeriod
						.ToOffset(VietnamOffset)
						.DateTime),
				invoice.PaymentDeadlineAt,
				invoice.Status,
				invoice.TotalAmount,
				"VND",
				invoice.CreatedByStaff,
				invoice.CreatedAt,
				invoice.UpdatedAt,
				invoice.InvoiceDetails
					.Select(
						detail =>
							new TenantInvoiceDraftLineResponse(
								detail.Id,
								detail.ServiceId,
								detail.TenantService.Code,
								detail.TenantService.Name,
								detail.Quantity,
								detail.UnitPrice,
								detail.Amount,
								detail.Description))
					.ToList());

			return UpdateTenantInvoiceDraftResult.Success(response);
		}//

		private static string? NormalizeDescription(string? value)
		{
			return string.IsNullOrWhiteSpace(value)
				? null
				: value.Trim();
		}

		private static string? NormalizeNote(string? value)
		{
			return string.IsNullOrWhiteSpace(value)
				? null
				: value.Trim();
		}

		private static object CreateSnapshot(
			Invoice invoice)
		{
			return new
			{
				invoice.Id,
				invoice.PaymentDeadlineAt,
				invoice.Note,
				invoice.TotalAmount,
				Details = invoice.InvoiceDetails
					.Select(x => new
					{
						x.Id,
						x.Quantity,
						x.UnitPrice,
						x.Amount,
						x.Description,
					})
					.ToList()
			};
		}

		private async Task<bool> IsActiveStaffAsync(
			Guid userId,
			Guid tenantId, 
			CancellationToken cancellationToken)
		{
			return await dbcontext.UserRoles
				.AsNoTracking()
				.AnyAsync(x =>
					x.UserId == userId &&
					x.TenantId == tenantId &&
					x.Scope == RoleScopeEnum.Tenant &&
					x.RevokedAt == null &&
					x.Role.Scope == RoleScopeEnum.Tenant &&
					x.Role.TenantId == tenantId &&
					x.Role.Code == DbInitializer.StaffRoleCode &&
					!x.Role.IsDeleted &&
					x.User.TenantId == tenantId &&
					!x.User.IsDeleted &&
					x.User.Status == UserStatusEnum.Active,
				cancellationToken);
		}

		private bool TryGetIdentity(
			out Guid userId,
			out Guid tenantId)
		{
			userId = Guid.Empty;
			tenantId = Guid.Empty;

			var principal = httpAccessor.HttpContext?.User;

			return Guid.TryParse(
					principal?.FindFirstValue(AppClaimTypes.Subject), out userId) &&
				Guid.TryParse(
					principal?.FindFirstValue(AppClaimTypes.TenantId), out tenantId);

		}
	}
}
