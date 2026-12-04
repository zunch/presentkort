namespace Presentkort.Listings;

/// <summary>The Listings module's public functions: the merchant list, publishing a listing and the queries the pages use.</summary>
public interface IListings
{
    /// <summary>Adds a merchant to the merchant list, refusing an empty name or one already on the list (case and surrounding spaces ignored).</summary>
    Task<AddMerchantResult> AddMerchantAsync(string? name, CancellationToken ct = default);

    /// <summary>The merchant list in Swedish alphabetical order, each merchant with its number of active listings.</summary>
    Task<IReadOnlyList<MerchantSummary>> GetMerchantListAsync(CancellationToken ct = default);

    /// <summary>
    /// Publishes a listing for the seller, active at once, or refuses it with the reason per field. The caller has
    /// checked that the seller may publish.
    /// </summary>
    Task<PublishResult> PublishAsync(PublishRequest request, CancellationToken ct = default);

    /// <summary>The active listings, newest first, at one merchant or at all.</summary>
    Task<IReadOnlyList<ListingSummary>> GetActiveListingsAsync(Guid? merchantId, CancellationToken ct = default);

    /// <summary>A listing without its code, or null when it does not exist.</summary>
    Task<ListingDetails?> GetListingAsync(Guid listingId, CancellationToken ct = default);

    /// <summary>The seller's own listings in every status, newest change first.</summary>
    Task<IReadOnlyList<MyListingSummary>> GetMyListingsAsync(Guid sellerId, CancellationToken ct = default);

    /// <summary>The seller's own listing with its decrypted code, or null when it does not exist or is another seller's.</summary>
    Task<MyListing?> GetMyListingAsync(Guid sellerId, Guid listingId, CancellationToken ct = default);
}

public enum ListingStatus
{
    Active,
    Reserved,
    Sold,
    Removed,
}

/// <param name="Error">The reason the merchant was refused, or null when it was added.</param>
public sealed record AddMerchantResult(Guid? MerchantId, string? Error)
{
    public bool Added => MerchantId is not null;
}

public sealed record MerchantSummary(Guid Id, string Name, int ActiveListingCount);

/// <summary>The seller's entries on the publish form, as entered: whole kronor and a date as yyyy-MM-dd.</summary>
public sealed record PublishRequest(Guid SellerId, Guid? MerchantId, string? Balance, string? Price, string? ValidUntil, string? Code);

/// <param name="Errors">The reason per field, keyed by the name of the <see cref="PublishRequest"/> property; empty when published.</param>
public sealed record PublishResult(Guid? ListingId, IReadOnlyDictionary<string, string> Errors)
{
    public bool Published => ListingId is not null;
}

public sealed record ListingSummary(Guid Id, string MerchantName, int Price, int Balance, DateOnly ValidUntil);

public sealed record ListingDetails(
    Guid Id, Guid SellerId, string MerchantName, int Price, int Balance, DateOnly ValidUntil, ListingStatus Status, DateTimeOffset CreatedAt);

public sealed record MyListingSummary(
    Guid Id, string MerchantName, int Price, int Balance, DateOnly ValidUntil, ListingStatus Status, DateTimeOffset ChangedAt);

public sealed record MyListing(
    Guid Id, string MerchantName, int Price, int Balance, DateOnly ValidUntil, ListingStatus Status, DateTimeOffset CreatedAt, string Code);
