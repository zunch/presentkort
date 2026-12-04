using System.Security.Claims;

namespace Presentkort.Accounts;

/// <summary>The Accounts module's public functions for other modules.</summary>
public interface IAccounts
{
    /// <summary>The logged-in account of a session, or null for a logged-out visitor.</summary>
    Task<CurrentAccount?> GetCurrentAccountAsync(ClaimsPrincipal user, CancellationToken ct = default);

    /// <summary>An account's name and email address, or null when the account does not exist.</summary>
    Task<AccountDetails?> GetAccountDetailsAsync(Guid accountId, CancellationToken ct = default);

    /// <summary>The account's recipient account: the status of its newest application, where a cancelled one leaves none.</summary>
    Task<RecipientAccount> GetRecipientAccountAsync(Guid accountId, CancellationToken ct = default);

    /// <summary>Whether the account may publish listings: it has an opened recipient account.</summary>
    Task<bool> MayPublishAsync(Guid accountId, CancellationToken ct = default);

    /// <summary>Records a new application at the payment provider as applied; it becomes the account's newest.</summary>
    Task RecordRecipientAccountApplicationAsync(Guid accountId, string providerReference, CancellationToken ct = default);

    /// <summary>
    /// Applies the payment provider's outcome to the application with the reference. Changes it only while it is the
    /// account's newest application and still applied; returns whether it changed.
    /// </summary>
    Task<bool> ApplyRecipientAccountOutcomeAsync(string providerReference, RecipientAccountOutcome outcome, CancellationToken ct = default);
}

/// <param name="Email">Null until the account has entered an email address on the create-account page.</param>
/// <param name="HasPlatformOwnerRole">Whether the session has been given the platform owner role with the platform owner password.</param>
public sealed record CurrentAccount(Guid Id, string Name, string? Email, bool HasPlatformOwnerRole);

public sealed record AccountDetails(Guid Id, string Name, string? Email);

/// <param name="ProviderReference">The payment provider's reference of the newest application, or null when there is none.</param>
public sealed record RecipientAccount(RecipientAccountStatus Status, string? ProviderReference);

public enum RecipientAccountStatus
{
    /// <summary>No application, or the newest was cancelled.</summary>
    None,
    Applied,
    Opened,
    Denied,
}

public enum RecipientAccountOutcome
{
    Opened,
    Denied,
    Cancelled,
}

public static class PlatformOwnerRole
{
    /// <summary>The authorization policy the platform owner's pages require.</summary>
    public const string Policy = "PlatformOwner";

    internal const string Role = "PlatformOwner";
}
