using Microsoft.EntityFrameworkCore;
using Presentkort.Shared.Persistence;

namespace Presentkort.Listings;

internal sealed class ListingsDbContext(DbContextOptions<ListingsDbContext> options, UnitOfWork unitOfWork)
    : ModuleDbContext(options, unitOfWork)
{
    public const string ListingTable = ListingsModule.TablePrefix + "listing";

    /// <summary>At most one listing in a blocking status per code HMAC: the duplicate check under concurrent publishing.</summary>
    public const string BlockingCodeIndex = "ix_listings_listing_code_hmac_blocking";

    public DbSet<Merchant> Merchants => Set<Merchant>();
    public DbSet<Listing> Listings => Set<Listing>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Merchant>(merchant =>
        {
            merchant.ToTable(ListingsModule.TablePrefix + "merchant");
            merchant.HasKey(m => m.Id);
            merchant.Property(m => m.Name).HasMaxLength(Merchant.MaxNameLength);
            merchant.Property(m => m.NormalizedName).HasMaxLength(Merchant.MaxNameLength);
            merchant.HasIndex(m => m.NormalizedName).IsUnique();
        });

        modelBuilder.Entity<Listing>(listing =>
        {
            listing.ToTable(ListingTable);
            listing.HasKey(l => l.Id);
            listing.HasOne<Merchant>().WithMany().HasForeignKey(l => l.MerchantId);
            listing.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);
            listing.Property(l => l.EncryptedCode).HasMaxLength(1000);
            listing.HasIndex(l => l.CodeHmac)
                .IsUnique()
                .HasFilter("\"Status\" IN ('Active', 'Reserved', 'Sold')")
                .HasDatabaseName(BlockingCodeIndex);
            listing.HasIndex(l => new { l.Status, l.CreatedAt });
            listing.HasIndex(l => l.SellerId);
        });
    }
}

internal sealed class Merchant
{
    public const int MaxNameLength = 100;

    public Guid Id { get; init; }
    public required string Name { get; init; }

    /// <summary>The name trimmed and in lower case, which two merchants on the list never share.</summary>
    public required string NormalizedName { get; init; }

    public DateTimeOffset AddedAt { get; init; }

    public static string Normalize(string name) => name.Trim().ToLowerInvariant();
}

internal sealed class Listing
{
    public Guid Id { get; init; }

    /// <summary>The seller's account id in the Accounts module.</summary>
    public Guid SellerId { get; init; }

    public Guid MerchantId { get; init; }

    /// <summary>In whole kronor.</summary>
    public int Balance { get; init; }

    /// <summary>In whole kronor.</summary>
    public int Price { get; init; }

    public DateOnly ValidUntil { get; init; }

    /// <summary>The code as the seller wrote it, encrypted with its key id (ADR-005); never stored in plain text.</summary>
    public required string EncryptedCode { get; init; }

    /// <summary>HMAC of the merchant id and the normalized code, for the duplicate check.</summary>
    public required byte[] CodeHmac { get; init; }

    public ListingStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset ChangedAt { get; set; }
}
