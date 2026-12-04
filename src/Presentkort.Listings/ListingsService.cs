using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Presentkort.Shared.Configuration;
using Presentkort.Shared.Formatting;
using Presentkort.Shared.GiftCardCodes;
using Presentkort.Shared.Persistence;

namespace Presentkort.Listings;

internal sealed class ListingsService(
    ListingsDbContext db,
    UnitOfWork unitOfWork,
    GiftCardCodeProtector protector,
    IOptions<AppSettings> settings,
    TimeProvider time) : IListings
{
    public async Task<AddMerchantResult> AddMerchantAsync(string? name, CancellationToken ct = default)
    {
        var trimmed = name?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            return new AddMerchantResult(null, ListingErrors.Required);
        }

        if (trimmed.Length > Merchant.MaxNameLength)
        {
            return new AddMerchantResult(null, ListingErrors.MerchantNameTooLong);
        }

        var normalized = Merchant.Normalize(trimmed);
        if (await db.Merchants.AnyAsync(m => m.NormalizedName == normalized, ct))
        {
            return new AddMerchantResult(null, ListingErrors.MerchantExists);
        }

        var merchant = new Merchant
        {
            Id = Guid.CreateVersion7(),
            Name = trimmed,
            NormalizedName = normalized,
            AddedAt = time.GetUtcNow(),
        };
        try
        {
            await unitOfWork.RunAsync(async t =>
            {
                db.Merchants.Add(merchant);
                await db.SaveChangesAsync(t);
            }, ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // The same name was added at the same time.
            return new AddMerchantResult(null, ListingErrors.MerchantExists);
        }

        return new AddMerchantResult(merchant.Id, null);
    }

    public async Task<IReadOnlyList<MerchantSummary>> GetMerchantListAsync(CancellationToken ct = default)
    {
        var merchants = await db.Merchants.AsNoTracking()
            .Select(m => new MerchantSummary(m.Id, m.Name,
                db.Listings.Count(l => l.MerchantId == m.Id && l.Status == ListingStatus.Active)))
            .ToListAsync(ct);
        return merchants.OrderBy(m => m.Name, SwedishFormat.NameOrder).ToList();
    }

    public async Task<PublishResult> PublishAsync(PublishRequest request, CancellationToken ct = default)
    {
        var errors = new Dictionary<string, string>();

        if (request.MerchantId is not { } merchantId || !await db.Merchants.AnyAsync(m => m.Id == merchantId, ct))
        {
            errors[nameof(PublishRequest.MerchantId)] = ListingErrors.Required;
        }

        var balance = ParseKronor(request.Balance, nameof(PublishRequest.Balance), errors);
        if (balance <= 0)
        {
            errors[nameof(PublishRequest.Balance)] = ListingErrors.BalanceNotPositive;
        }

        var price = ParseKronor(request.Price, nameof(PublishRequest.Price), errors);
        if (price is { } p && (p <= 0 || (balance > 0 && p > balance)))
        {
            errors[nameof(PublishRequest.Price)] = ListingErrors.PriceRule(balance > 0 ? balance : null);
        }

        var validUntil = ParseDate(request.ValidUntil, errors);
        if (validUntil is { } date && SwedishFormat.EndOfDay(date) - time.GetUtcNow() < settings.Value.ComplaintPeriod)
        {
            errors[nameof(PublishRequest.ValidUntil)] = ListingErrors.ValidUntilTooSoon;
        }

        var normalizedCode = NormalizeCode(request.Code);
        if (normalizedCode.Length == 0)
        {
            errors[nameof(PublishRequest.Code)] = ListingErrors.Required;
        }
        else if (request.Code!.Length > MaxCodeLength)
        {
            errors[nameof(PublishRequest.Code)] = ListingErrors.CodeTooLong;
        }

        if (errors.Count > 0)
        {
            return Refused(errors);
        }

        var hmac = CodeHmac(request.MerchantId!.Value, normalizedCode);
        if (await db.Listings.AnyAsync(l => l.CodeHmac == hmac && BlockingStatuses.Contains(l.Status), ct))
        {
            return Refused(DuplicateCode());
        }

        var now = time.GetUtcNow();
        var listing = new Listing
        {
            Id = Guid.CreateVersion7(),
            SellerId = request.SellerId,
            MerchantId = request.MerchantId.Value,
            Balance = balance!.Value,
            Price = price!.Value,
            ValidUntil = validUntil!.Value,
            EncryptedCode = protector.Encrypt(request.Code!),
            CodeHmac = hmac,
            Status = ListingStatus.Active,
            CreatedAt = now,
            ChangedAt = now,
        };
        try
        {
            await unitOfWork.RunAsync(async t =>
            {
                db.Listings.Add(listing);
                await db.SaveChangesAsync(t);
            }, ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: ListingsDbContext.BlockingCodeIndex,
        })
        {
            // The same code at the same merchant was published at the same time; the database let only one through.
            return Refused(DuplicateCode());
        }

        return new PublishResult(listing.Id, new Dictionary<string, string>());
    }

    public async Task<IReadOnlyList<ListingSummary>> GetActiveListingsAsync(Guid? merchantId, CancellationToken ct = default) =>
        await (from l in db.Listings.AsNoTracking()
               join m in db.Merchants on l.MerchantId equals m.Id
               where l.Status == ListingStatus.Active && (merchantId == null || l.MerchantId == merchantId)
               orderby l.CreatedAt descending, l.Id descending
               select new ListingSummary(l.Id, m.Name, l.Price, l.Balance, l.ValidUntil))
            .ToListAsync(ct);

    public async Task<ListingDetails?> GetListingAsync(Guid listingId, CancellationToken ct = default) =>
        await (from l in db.Listings.AsNoTracking()
               join m in db.Merchants on l.MerchantId equals m.Id
               where l.Id == listingId
               select new ListingDetails(l.Id, l.SellerId, m.Name, l.Price, l.Balance, l.ValidUntil, l.Status, l.CreatedAt))
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<MyListingSummary>> GetMyListingsAsync(Guid sellerId, CancellationToken ct = default) =>
        await (from l in db.Listings.AsNoTracking()
               join m in db.Merchants on l.MerchantId equals m.Id
               where l.SellerId == sellerId
               orderby l.ChangedAt descending, l.Id descending
               select new MyListingSummary(l.Id, m.Name, l.Price, l.Balance, l.ValidUntil, l.Status, l.ChangedAt))
            .ToListAsync(ct);

    public async Task<MyListing?> GetMyListingAsync(Guid sellerId, Guid listingId, CancellationToken ct = default)
    {
        var listing = await (from l in db.Listings.AsNoTracking()
                             join m in db.Merchants on l.MerchantId equals m.Id
                             where l.Id == listingId && l.SellerId == sellerId
                             select new { l, MerchantName = m.Name })
            .SingleOrDefaultAsync(ct);
        return listing is null
            ? null
            : new MyListing(listing.l.Id, listing.MerchantName, listing.l.Price, listing.l.Balance, listing.l.ValidUntil,
                listing.l.Status, listing.l.CreatedAt, protector.Decrypt(listing.l.EncryptedCode));
    }

    private const int MaxCodeLength = 200;

    /// <summary>The statuses in which a listing blocks another listing with the same code at the same merchant (FR3).</summary>
    private static readonly ListingStatus[] BlockingStatuses = [ListingStatus.Active, ListingStatus.Reserved, ListingStatus.Sold];

    /// <summary>
    /// Two codes are the same code when they are equal with spaces and hyphens removed and case ignored, so
    /// "abcd-1234 " and "ABCD1234" are the same code.
    /// </summary>
    internal static string NormalizeCode(string? code) =>
        string.Concat((code ?? "").Where(c => !char.IsWhiteSpace(c) && c != '-')).ToUpperInvariant();

    /// <summary>The merchant's identity, not its name, scopes the duplicate check.</summary>
    internal byte[] CodeHmac(Guid merchantId, string normalizedCode) => protector.Hmac($"{merchantId:N}:{normalizedCode}");

    private static Dictionary<string, string> DuplicateCode() => new() { [nameof(PublishRequest.Code)] = ListingErrors.DuplicateCode };

    private static PublishResult Refused(Dictionary<string, string> errors) => new(null, errors);

    /// <summary>A whole amount of kronor; spaces between the digits are allowed, as in "1 000".</summary>
    private static int? ParseKronor(string? value, string field, Dictionary<string, string> errors)
    {
        var digits = string.Concat((value ?? "").Where(c => !char.IsWhiteSpace(c)));
        if (digits.Length == 0)
        {
            errors[field] = ListingErrors.Required;
            return null;
        }

        if (!int.TryParse(digits, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var amount))
        {
            errors[field] = ListingErrors.WholeKronor;
            return null;
        }

        return amount;
    }

    private static DateOnly? ParseDate(string? value, Dictionary<string, string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[nameof(PublishRequest.ValidUntil)] = ListingErrors.Required;
            return null;
        }

        if (!DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            errors[nameof(PublishRequest.ValidUntil)] = ListingErrors.InvalidDate;
            return null;
        }

        return date;
    }
}

/// <summary>The reasons shown at the field when a merchant or a listing is refused.</summary>
public static class ListingErrors
{
    public const string Required = "Obligatoriskt";
    public const string MerchantExists = "Det finns redan en handlare med det namnet.";
    public const string MerchantNameTooLong = "Namnet får vara högst 100 tecken.";
    public const string BalanceNotPositive = "Saldot ska vara större än 0.";
    public const string WholeKronor = "Ange beloppet i hela kronor.";
    public const string InvalidDate = "Ange datumet som ÅÅÅÅ-MM-DD.";
    public const string ValidUntilTooSoon = "Kortet måste gälla minst hela reklamationstiden.";
    public const string CodeTooLong = "Koden får vara högst 200 tecken.";
    public const string DuplicateCode = "Koden finns redan till salu eller är såld hos den här handlaren.";

    /// <summary>The price rule, with the balance when it is known.</summary>
    public static string PriceRule(int? balance) => balance is { } b
        ? $"Priset ska vara större än 0 och högst lika med saldot ({SwedishFormat.Kronor(b)})."
        : "Priset ska vara större än 0 och högst lika med saldot.";
}
