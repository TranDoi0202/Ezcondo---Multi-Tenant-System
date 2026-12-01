using EzCondo.BackEndServer.Contracts.TenantInvoices;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaPlatform;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public sealed class TenantInvoicePublishService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor,
		TimeProvider timeProvider)
		: ITenantInvoicePublishService
	{
		public async Task<PublishTenantInvoiceResult> PublishAsync(
			Guid invoiceId,
			PublishTenantInvoiceRequest request,
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if (!TryGetIdentity(
				out var userId,
				out var tenantId))
			{
				return PublishTenantInvoiceResult.Failed(
					PublishTenantInvoiceFailure.InvalidIdentity);
			}

			if (!await IsActiveStaffAsync(
				userId,
				tenantId,
				cancellationToken))
			{
				return PublishTenantInvoiceResult.Failed(
					PublishTenantInvoiceFailure.StaffRequired);
			}

			var tenantStatus = await dbcontext.Tenants
				.AsNoTracking()
				.Where(x => x.Id == tenantId)
				.Select(x => (TenantStatusEnum?)x.Status)
				.SingleOrDefaultAsync(cancellationToken);

			if (tenantStatus is null)
			{
				return PublishTenantInvoiceResult.Failed(
					PublishTenantInvoiceFailure.InvalidIdentity);
			}

			if (tenantStatus is not
				(TenantStatusEnum.Active or
				TenantStatusEnum.Trial))
			{
				return PublishTenantInvoiceResult.Failed(
					PublishTenantInvoiceFailure.TenantOperational);
			}

			if (request.ExpectedUpdatedAt is null)//
			{
				return PublishTenantInvoiceResult.Failed(
					PublishTenantInvoiceFailure.InvalidRequest);
			}

			var invoice = await dbcontext.Invoices
				.Include(x => x.Apartment)
				.Include(x => x.InvoiceDetails)
				.SingleOrDefaultAsync(x =>
					x.Id == invoiceId &&
					x.TenantId == tenantId &&
					!x.IsDeleted,
				cancellationToken);

			if (invoice is null)
			{
				return PublishTenantInvoiceResult.Failed(
					PublishTenantInvoiceFailure.InvoiceNotFound);
			}

			if (invoice.Status != TenantInvoiceStatus.Draft)
			{
				return PublishTenantInvoiceResult.Failed(
					PublishTenantInvoiceFailure.InvoiceNotDraft);
			}

			if (invoice.UpdatedAt != request.ExpectedUpdatedAt)
			{
				return PublishTenantInvoiceResult.Failed(
					PublishTenantInvoiceFailure.ConcurrencyConflict);
			}

			var now = timeProvider.GetUtcNow();

			if (invoice.PaymentDeadlineAt <= now)
			{
				return PublishTenantInvoiceResult.Failed(
					PublishTenantInvoiceFailure.InvalidPaymentDeadline);
			}

			if (invoice.InvoiceDetails.Count == 0)
			{
				return PublishTenantInvoiceResult.Failed(
					PublishTenantInvoiceFailure.InvalidInvoice);
			}

			foreach (var detail in invoice.InvoiceDetails)
			{
				if (detail.Quantity <= 0 ||
					detail.UnitPrice < 0 ||
					detail.Amount < 0)
				{
					return PublishTenantInvoiceResult.Failed(
						PublishTenantInvoiceFailure.InvalidInvoice);
				}

				var expectedAmount = decimal.Round(
					detail.Quantity * detail.UnitPrice,
					2,
					MidpointRounding.AwayFromZero);

				if (detail.Amount != expectedAmount)
				{
					return PublishTenantInvoiceResult.Failed(
						PublishTenantInvoiceFailure.InvalidInvoice);
				}
			}

			var expectedTotal = decimal.Round(
				invoice.InvoiceDetails.Sum(x => x.Amount),
				2,
				MidpointRounding.AwayFromZero);

			if (invoice.TotalAmount != expectedTotal)
			{
				return PublishTenantInvoiceResult.Failed(
					PublishTenantInvoiceFailure.InvalidInvoice);
			}

			invoice.Status = TenantInvoiceStatus.Published;
			invoice.PublishedAt = now;
			invoice.PublishedByStaff = userId;
			invoice.UpdatedByStaff = userId;

			try
			{
				await dbcontext.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateConcurrencyException)
			{
				return PublishTenantInvoiceResult.Failed(
					PublishTenantInvoiceFailure.ConcurrencyConflict);
			}

			var response = new TenantInvoicePublishedResponse(
				invoice.Id,
				invoice.TenantId,
				invoice.ApartmentId,
				invoice.Apartment.ApartmentNo,
				invoice.InvoiceNo,
				invoice.Status,
				invoice.BillingPeriod,
				invoice.PaymentDeadlineAt,
				invoice.TotalAmount,
				"VND",
				userId,
				invoice.PublishedAt.Value,
				invoice.UpdatedAt);

			return PublishTenantInvoiceResult.Success(response);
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

			var principal = httpContextAccessor.HttpContext?.User;

			return Guid.TryParse(principal?.FindFirstValue(AppClaimTypes.Subject),
					out userId) &&
				Guid.TryParse(principal?.FindFirstValue(AppClaimTypes.TenantId),
					out tenantId);
		}
	}
}
