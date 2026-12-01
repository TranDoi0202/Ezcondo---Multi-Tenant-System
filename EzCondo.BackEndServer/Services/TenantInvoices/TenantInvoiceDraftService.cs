using EzCondo.BackEndServer.Contracts.TenantInvoices;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Entities.SchemaTenant;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Npgsql;

namespace EzCondo.BackEndServer.Services.TenantInvoices
{
	public sealed class TenantInvoiceDraftService(
		ApplicationDbContext dbcontext,
		IHttpContextAccessor httpContextAccessor,
		TenantInvoiceDraftCalculator calculator,
		TimeProvider timeProvider)
		: ITenantInvoiceDraftService
	{
		private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

		public async Task<CreateTenantInvoiceDraftResult> CreateAsync(
			Guid apartmentId, 
			CreateTenantInvoiceDraftRequest request, 
			CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(request);

			if(!TryGetIdentity(
				out var userId, 
				out var tenantId))
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.InvalidIdentity);
			}

			var tenantStatus = await dbcontext.Tenants
				.AsNoTracking()
				.Where(x => x.Id == tenantId)
				.Select(x => (TenantStatusEnum?)x.Status)
				.SingleOrDefaultAsync(cancellationToken);

			if(tenantStatus is null)
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.InvalidIdentity);
			}

			if(tenantStatus is TenantStatusEnum.Suspended
				or TenantStatusEnum.Expired
				or TenantStatusEnum.Closed)
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.TenantNotOperational);
			}

			var isStaff = await IsActiveStaffAsync(
				userId,
				tenantId,
				cancellationToken);

			if (!isStaff)
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.StaffRequired);
			}

			if(request.BillingPeriod.Day != 1)
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.InvalidBillingPeriod);
			}

			var now = timeProvider.GetUtcNow();

			if(request.PaymentDeadlineAt <= now)
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.PaymentDeadlineInvalid);
			}

			var apartment = await dbcontext.Apartments
				.AsNoTracking()
				.Where(
					x =>
						x.Id == apartmentId &&
						x.TenantId == tenantId &&
						!x.IsDeleted)
				.Select(
					x => new ApartmentSnapshot(
						x.Id,
						x.TenantId,
						x.ApartmentNo,
						x.AreaM2))
				.SingleOrDefaultAsync(cancellationToken);

			if(apartment is null)
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.ApartmentNotFound);
			}

			var periodStartUtc = ToUtc(request.BillingPeriod);

			var periodEndUtc = ToUtc(request.BillingPeriod.AddMonths(1));

			var invoiceExists = await dbcontext.Invoices
				.AsNoTracking()
				.AnyAsync(
					x =>
						x.TenantId == tenantId &&
						x.ApartmentId == apartmentId &&
						!x.IsDeleted &&
						x.BillingPeriod >= periodStartUtc &&
						x.BillingPeriod < periodEndUtc,
					cancellationToken);

			if (invoiceExists)
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.InvoiceAlreadyExists);
			}

			var services = await dbcontext.Services
				.AsNoTracking()
				.Where(
					x =>
						x.TenantId == tenantId &&
						!x.IsDeleted)
				.Select(
					x => new ServiceRateSnapshot(
						x.Id,
						x.Code,
						x.Name,
						x.Price))
				.ToListAsync(cancellationToken);

			var serviceMap = services
				.Where(
					x =>
						TenantInvoiceServiceCodes.RequiredCodes
							.Contains(x.Code))
				.ToDictionary(
					x => x.Code,
					StringComparer.OrdinalIgnoreCase);

			var vehicles = await dbcontext.Set<ApartmentVehicleRegistration>()
				.AsNoTracking()
				.Where(
					x =>
						x.TenantId == tenantId &&
						x.ApartmentId == apartmentId &&
						x.IsActive)
				.Select(
					x => new VehicleRegistrationSnapshot(
						x.VehicleType,
						x.Quantity))
				.ToArrayAsync(cancellationToken);

			var readings = await dbcontext.Set<ApartmentUtilityReading>()
				.AsNoTracking()
				.Where(
					x =>
						x.TenantId == tenantId &&
						x.ApartmentId == apartmentId &&
						x.BillingPeriod == request.BillingPeriod)
				.Select(x => new
				{
					x.UtilityType,
					x.PreviousReading,
					x.CurrentReading
				})
				.ToListAsync(cancellationToken);

			var electricity = readings
				.Where(
					x =>
						x.UtilityType == UtilityTypeEnum.Electricity)
				.Select(
					x => new UtilityReadingSnapshot(
						x.UtilityType,
						x.PreviousReading,
						x.CurrentReading))
				.SingleOrDefault();

			var water = readings
				.Where(x =>
					x.UtilityType == UtilityTypeEnum.Water)
				.Select(x => new UtilityReadingSnapshot(
					x.UtilityType,
					x.PreviousReading,
					x.CurrentReading))
				.SingleOrDefault();

			IReadOnlyList<CalculatedInvoiceLine> calculatedLines;

			try
			{
				calculatedLines = calculator.Calculate(
					new TenantInvoiceCalculationInput(
						apartment.AreaM2,
						serviceMap,
						vehicles,
						electricity,
						water));
			}
			catch (RequiredServiceMissingException)
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.RequiredServiceMissing);
			}
			catch (ServicePriceInvalidException)
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.ServicePriceInvalid);
			}
			catch (UtilityReadingMissingException)
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.UtilityReadingMissing);
			}
			catch (UtilityReadingInvalidException)
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.UtilityReadingInvalid);
			}
			catch (VehicleRegistrationInvalidException)
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.VehicleRegistrationInvalid);
			}

			var invoice = new Invoice
			{
				Id = Guid.NewGuid(),
				TenantId = tenantId,
				ApartmentId = apartmentId,
				InvoiceNo = GenerateInvoiceNo(request.BillingPeriod),
				Status = TenantInvoiceStatus.Draft,
				BillingPeriod = periodStartUtc,
				PaymentDeadlineAt = request.PaymentDeadlineAt.ToUniversalTime(),
				TotalAmount = calculatedLines.Sum(x => x.Amount),
				Note = NormalizeNote(request.Note),
				CreatedByStaff = userId
			};

			foreach(var line in calculatedLines)
			{
				invoice.InvoiceDetails.Add(
					new InvoiceDetail
					{
						Id = Guid.NewGuid(),
						TenantId = tenantId,
						InvoiceId = invoice.Id,
						ServiceId = line.ServiceId,
						Quantity = line.Quantity,
						UnitPrice = line.UnitPrice,
						Amount = line.Amount,
						Description = $"{line.ServiceCode}: {line.Description}"
					});
			}

			dbcontext.Invoices.Add(invoice);

			try
			{
				await dbcontext.SaveChangesAsync(cancellationToken);
			}
			catch (DbUpdateException ex)
				when (ex.InnerException is PostgresException postgresException
					&& postgresException.SqlState == PostgresErrorCodes.UniqueViolation
					&& postgresException.ConstraintName
						== "UX_invoices_active_tenant_apartment_period")
			{
				return CreateTenantInvoiceDraftResult.Failed(
					CreateTenantInvoiceDraftFailure.InvoiceAlreadyExists);
			}

			var response = new TenantInvoiceDraftResponse(
				invoice.Id,
				invoice.TenantId,
				invoice.ApartmentId,
				apartment.ApartmentNo,
				invoice.InvoiceNo,
				request.BillingPeriod,
				invoice.PaymentDeadlineAt,
				invoice.Status,
				invoice.TotalAmount,
				"VND",
				invoice.CreatedByStaff,
				invoice.CreatedAt,
				invoice.UpdatedAt,
				invoice.InvoiceDetails
					.Join(
						services,
						detail => detail.ServiceId,
						service => service.Id,
						(detail, service) =>
							new TenantInvoiceDraftLineResponse(
								detail.Id,
								detail.ServiceId,
								service.Code,
								service.Name,
								detail.Quantity,
								detail.UnitPrice,
								detail.Amount,
								detail.Description))
					.ToList());

			return CreateTenantInvoiceDraftResult.Success(response);
		}//

		private async Task<bool> IsActiveStaffAsync(
			Guid userId,
			Guid tenantId,
			CancellationToken cancellationToken)
		{
			return await dbcontext.UserRoles
				.AsNoTracking()
				.AnyAsync(
					x =>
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

			var userIdValue = principal?.FindFirstValue(AppClaimTypes.Subject);

			var tenantIdValue = principal?.FindFirstValue(AppClaimTypes.TenantId);

			return Guid.TryParse(userIdValue, out userId) &&
				Guid.TryParse(tenantIdValue, out tenantId);
		}

		private static DateTimeOffset ToUtc(DateOnly date)
		{
			var local = new DateTimeOffset(
				date.ToDateTime(
					TimeOnly.MinValue,
					DateTimeKind.Unspecified),
				VietnamOffset);

			return local.ToUniversalTime();
		}

		private static string? NormalizeNote(string? note)
		{
			return string.IsNullOrWhiteSpace(note)
				? null
				: note.Trim();
		}

		private static string GenerateInvoiceNo(DateOnly billingPeriod)
		{
			var suffix = Guid.NewGuid()
				.ToString("N")
				.Substring(0, 10)
				.ToUpperInvariant();

			return $"INV-{billingPeriod:yyyyMM}-{suffix}";
		}

		private sealed record ApartmentSnapshot(
			Guid Id,
			Guid TenantId,
			string ApartmentNo,
			decimal AreaM2);
	}
}
