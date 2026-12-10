using EzCondo.BackEndServer.Contracts.ResidentInvoices;
using EzCondo.BackEndServer.Data;
using EzCondo.BackEndServer.Data.Enums;
using EzCondo.BackEndServer.Infrastructure.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EzCondo.BackEndServer.Services.ResidentInvoices;

public sealed class ResidentInvoiceQueryService(
    ApplicationDbContext dbContext,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider timeProvider)
    : IResidentInvoiceQueryService
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private static readonly TenantInvoiceStatus[] VisibleStatuses =
    [TenantInvoiceStatus.Published, TenantInvoiceStatus.Unpaid, TenantInvoiceStatus.Paid];

    public async Task<ResidentInvoiceListResult> GetListAsync(ResidentInvoiceListRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var identity = await ResolveResidentAsync(cancellationToken);
        if (identity.Failure != ResidentInvoiceQueryFailure.None)
            return ResidentInvoiceListResult.Failed(identity.Failure);
        if (!TryParseFilters(request, out var filter))
            return ResidentInvoiceListResult.Failed(ResidentInvoiceQueryFailure.InvalidRequest);

        var now = timeProvider.GetUtcNow();
        var query = BuildAuthorizedInvoiceQuery(identity.UserId, identity.TenantId, now);
        if (filter.Status is not null)
            query = query.Where(x => x.Status == filter.Status.Value);
        if (filter.Overdue)
            query = query.Where(x => (x.Status == TenantInvoiceStatus.Published || x.Status == TenantInvoiceStatus.Unpaid) && x.PaymentDeadlineAt <= now);
        if (filter.FromPeriod is not null)
            query = query.Where(x => x.BillingPeriod >= filter.FromPeriod.Value);
        if (filter.ToPeriodExclusive is not null)
            query = query.Where(x => x.BillingPeriod < filter.ToPeriodExclusive.Value);
        if (request.ApartmentId is not null)
            query = query.Where(x => x.ApartmentId == request.ApartmentId.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)filter.PageSize);
        if (totalCount == 0 || filter.Page > totalPages)
        {
            return ResidentInvoiceListResult.Success(new ResidentInvoiceListResponse(
                filter.Page, filter.PageSize, totalCount, totalPages, Array.Empty<ResidentInvoiceListItemResponse>()));
        }

        var rows = await ApplyOrdering(query, filter.Sort)
            .Skip(checked((filter.Page - 1) * filter.PageSize))
            .Take(filter.PageSize)
            .Select(x => new InvoiceListRow(x.Id, x.InvoiceNo, x.ApartmentId, x.Apartment.ApartmentNo,
                x.BillingPeriod, x.PublishedAt, x.PaymentDeadlineAt, x.TotalAmount, x.Status))
            .ToListAsync(cancellationToken);
        var attempts = await GetLatestAttemptsAsync(rows.Select(x => x.InvoiceId), identity.TenantId, cancellationToken);
        var items = rows.Select(x => ToListItem(x, now, attempts.GetValueOrDefault(x.InvoiceId))).ToList();

        return ResidentInvoiceListResult.Success(new ResidentInvoiceListResponse(
            filter.Page, filter.PageSize, totalCount, totalPages, items));
    }

    public async Task<ResidentInvoiceDetailResult> GetDetailAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        if (invoiceId == Guid.Empty)
            return ResidentInvoiceDetailResult.Failed(ResidentInvoiceQueryFailure.InvalidRequest);

        var identity = await ResolveResidentAsync(cancellationToken);
        if (identity.Failure != ResidentInvoiceQueryFailure.None)
            return ResidentInvoiceDetailResult.Failed(identity.Failure);

        var now = timeProvider.GetUtcNow();
        var invoice = await BuildAuthorizedInvoiceQuery(identity.UserId, identity.TenantId, now)
            .Where(x => x.Id == invoiceId)
            .Select(x => new InvoiceDetailRow(x.Id, x.InvoiceNo, x.ApartmentId, x.Apartment.ApartmentNo,
                x.BillingPeriod, x.PublishedAt, x.PaymentDeadlineAt, x.TotalAmount, x.Status, x.Note))
            .SingleOrDefaultAsync(cancellationToken);
        if (invoice is null)
            return ResidentInvoiceDetailResult.Failed(ResidentInvoiceQueryFailure.InvoiceNotFound);

        var details = await dbContext.InvoiceDetails
            .AsNoTracking()
            .Where(x => x.TenantId == identity.TenantId && x.InvoiceId == invoice.InvoiceId)
            .OrderBy(x => x.Id)
            .Select(x => new ResidentInvoiceLineResponse(x.Id, x.ServiceId, x.TenantService.Code,
                x.TenantService.Name, x.Quantity, x.UnitPrice, x.Amount, x.Description))
            .ToListAsync(cancellationToken);
        var latestAttempt = await dbContext.InvoicePaymentAttempts
            .AsNoTracking()
            .Where(x => x.TenantId == identity.TenantId && x.InvoiceId == invoice.InvoiceId)
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Select(x => new ResidentInvoicePaymentAttemptResponse(x.Status, x.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        return ResidentInvoiceDetailResult.Success(new ResidentInvoiceDetailResponse(
            invoice.InvoiceId, invoice.InvoiceNo, invoice.ApartmentId, invoice.ApartmentNo,
            DateOnly.FromDateTime(invoice.BillingPeriod.ToOffset(VietnamOffset).DateTime), invoice.PublishedAt,
            invoice.PaymentDeadlineAt, invoice.TotalAmount, invoice.Status, invoice.Note,
            IsOverdue(invoice.Status, invoice.PaymentDeadlineAt, now),
            CanPay(invoice.Status, invoice.PaymentDeadlineAt, now), latestAttempt, details));
    }

    private IQueryable<Data.Entities.SchemaTenant.Invoice> BuildAuthorizedInvoiceQuery(Guid userId, Guid tenantId, DateTimeOffset now)
    {
        return dbContext.Invoices.AsNoTracking().Where(x =>
            x.TenantId == tenantId && !x.IsDeleted && VisibleStatuses.Contains(x.Status) &&
            dbContext.Contracts.Any(contract =>
                contract.TenantId == tenantId && contract.ApartmentId == x.ApartmentId &&
                contract.ResidentId == userId && !contract.IsDeleted &&
                contract.StartsAt <= now && contract.EndsAt > now));
    }

    private async Task<ResidentIdentityResult> ResolveResidentAsync(CancellationToken cancellationToken)
    {
        var principal = httpContextAccessor.HttpContext?.User;
        if (!Guid.TryParse(principal?.FindFirstValue(AppClaimTypes.Subject), out var userId) ||
            !Guid.TryParse(principal?.FindFirstValue(AppClaimTypes.TenantId), out var tenantId))
            return ResidentIdentityResult.Failed(ResidentInvoiceQueryFailure.InvalidIdentity);

        var userIsActive = await dbContext.Users.AsNoTracking().AnyAsync(x =>
            x.Id == userId && x.TenantId == tenantId && !x.IsDeleted && x.Status == UserStatusEnum.Active,
            cancellationToken);
        if (!userIsActive)
            return ResidentIdentityResult.Failed(ResidentInvoiceQueryFailure.InvalidIdentity);

        var isResident = await dbContext.UserRoles.AsNoTracking().AnyAsync(x =>
            x.UserId == userId && x.TenantId == tenantId && x.Scope == RoleScopeEnum.Tenant && x.RevokedAt == null &&
            x.Role.Scope == RoleScopeEnum.Tenant && x.Role.TenantId == tenantId &&
            x.Role.Code == DbInitializer.ResidentRoleCode && !x.Role.IsDeleted,
            cancellationToken);
        if (!isResident)
            return ResidentIdentityResult.Failed(ResidentInvoiceQueryFailure.NotResident);

        var tenantIsOperational = await dbContext.Tenants.AsNoTracking().AnyAsync(x =>
            x.Id == tenantId && (x.Status == TenantStatusEnum.Trial || x.Status == TenantStatusEnum.Active),
            cancellationToken);
        if (!tenantIsOperational)
            return ResidentIdentityResult.Failed(ResidentInvoiceQueryFailure.TenantNotOperational);

        return ResidentIdentityResult.Success(userId, tenantId);
    }

    private static bool TryParseFilters(ResidentInvoiceListRequest request, out InvoiceFilter filter)
    {
        filter = default;
        if (request.Page < 1 || request.PageSize is < 1 or > 50)
            return false;

        var statusText = request.Status?.Trim().ToLowerInvariant();
        TenantInvoiceStatus? status = statusText switch
        {
            null or "" or "all" => null,
            "published" => TenantInvoiceStatus.Published,
            "unpaid" => TenantInvoiceStatus.Unpaid,
            "paid" => TenantInvoiceStatus.Paid,
            "overdue" => null,
            _ => null
        };
        if (statusText is not (null or "" or "all" or "published" or "unpaid" or "paid" or "overdue"))
            return false;

        DateTimeOffset? fromPeriod = request.FromPeriod is { } from ? ToUtcStart(from) : null;
        DateTimeOffset? toPeriodExclusive = request.ToPeriod is { } to ? ToUtcStart(to.AddMonths(1)) : null;
        if (fromPeriod is not null && toPeriodExclusive is not null && fromPeriod >= toPeriodExclusive)
            return false;

        var sort = request.Sort?.Trim().ToLowerInvariant() switch
        {
            null or "" or "period_desc" => InvoiceSort.PeriodDescending,
            "deadline_asc" => InvoiceSort.DeadlineAscending,
            "amount_desc" => InvoiceSort.AmountDescending,
            _ => InvoiceSort.Invalid
        };
        if (sort == InvoiceSort.Invalid)
            return false;

        filter = new InvoiceFilter(request.Page, request.PageSize, status, statusText == "overdue", fromPeriod, toPeriodExclusive, sort);
        return true;
    }

    private static IQueryable<Data.Entities.SchemaTenant.Invoice> ApplyOrdering(IQueryable<Data.Entities.SchemaTenant.Invoice> query, InvoiceSort sort) => sort switch
    {
        InvoiceSort.DeadlineAscending => query.OrderBy(x => x.PaymentDeadlineAt).ThenByDescending(x => x.BillingPeriod).ThenBy(x => x.Id),
        InvoiceSort.AmountDescending => query.OrderByDescending(x => x.TotalAmount).ThenByDescending(x => x.BillingPeriod).ThenBy(x => x.Id),
        _ => query.OrderByDescending(x => x.BillingPeriod).ThenBy(x => x.Id)
    };

    private async Task<Dictionary<Guid, ResidentInvoicePaymentAttemptResponse>> GetLatestAttemptsAsync(IEnumerable<Guid> invoiceIds, Guid tenantId, CancellationToken cancellationToken)
    {
        var ids = invoiceIds.ToArray();
        if (ids.Length == 0)
            return [];
        var rows = await dbContext.InvoicePaymentAttempts.AsNoTracking()
            .Where(x => x.TenantId == tenantId && ids.Contains(x.InvoiceId))
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Select(x => new PaymentAttemptRow(x.InvoiceId, x.Status, x.CreatedAt))
            .ToListAsync(cancellationToken);
        return rows.GroupBy(x => x.InvoiceId).ToDictionary(group => group.Key, group =>
        {
            var latest = group.First();
            return new ResidentInvoicePaymentAttemptResponse(latest.Status, latest.CreatedAt);
        });
    }

    private static ResidentInvoiceListItemResponse ToListItem(InvoiceListRow row, DateTimeOffset now, ResidentInvoicePaymentAttemptResponse? latestAttempt) =>
        new(row.InvoiceId, row.InvoiceNo, row.ApartmentId, row.ApartmentNo,
            DateOnly.FromDateTime(row.BillingPeriod.ToOffset(VietnamOffset).DateTime), row.PublishedAt, row.PaymentDeadlineAt,
            row.TotalAmount, row.Status, IsOverdue(row.Status, row.PaymentDeadlineAt, now),
            CanPay(row.Status, row.PaymentDeadlineAt, now), latestAttempt);

    private static bool IsOverdue(TenantInvoiceStatus status, DateTimeOffset deadline, DateTimeOffset now) =>
        (status == TenantInvoiceStatus.Published || status == TenantInvoiceStatus.Unpaid) && deadline <= now;
    private static bool CanPay(TenantInvoiceStatus status, DateTimeOffset deadline, DateTimeOffset now) =>
        (status == TenantInvoiceStatus.Published || status == TenantInvoiceStatus.Unpaid) && deadline > now;
    private static DateTimeOffset ToUtcStart(DateOnly value) => new(value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

    private sealed record ResidentIdentityResult(Guid UserId, Guid TenantId, ResidentInvoiceQueryFailure Failure)
    {
        public static ResidentIdentityResult Success(Guid userId, Guid tenantId) => new(userId, tenantId, ResidentInvoiceQueryFailure.None);
        public static ResidentIdentityResult Failed(ResidentInvoiceQueryFailure failure) => new(Guid.Empty, Guid.Empty, failure);
    }
    private readonly record struct InvoiceFilter(int Page, int PageSize, TenantInvoiceStatus? Status, bool Overdue, DateTimeOffset? FromPeriod, DateTimeOffset? ToPeriodExclusive, InvoiceSort Sort);
    private enum InvoiceSort { Invalid = 0, PeriodDescending, DeadlineAscending, AmountDescending }
    private sealed record InvoiceListRow(Guid InvoiceId, string InvoiceNo, Guid ApartmentId, string ApartmentNo, DateTimeOffset BillingPeriod, DateTimeOffset? PublishedAt, DateTimeOffset PaymentDeadlineAt, decimal TotalAmount, TenantInvoiceStatus Status);
    private sealed record InvoiceDetailRow(Guid InvoiceId, string InvoiceNo, Guid ApartmentId, string ApartmentNo, DateTimeOffset BillingPeriod, DateTimeOffset? PublishedAt, DateTimeOffset PaymentDeadlineAt, decimal TotalAmount, TenantInvoiceStatus Status, string? Note);
    private sealed record PaymentAttemptRow(Guid InvoiceId, InvoicePaymentAttemptStatus Status, DateTimeOffset CreatedAt);
}