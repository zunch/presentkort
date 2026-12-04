using System.Security.Claims;

namespace Presentkort.Accounts;

/// <summary>The Accounts module's public functions for other modules.</summary>
public interface IAccounts
{
    /// <summary>The logged-in account of a session, or null for a logged-out visitor.</summary>
    Task<CurrentAccount?> GetCurrentAccountAsync(ClaimsPrincipal user, CancellationToken ct = default);

    /// <summary>An account's name and email address, or null when the account does not exist.</summary>
    Task<AccountDetails?> GetAccountDetailsAsync(Guid accountId, CancellationToken ct = default);
}

/// <param name="Email">Null until the account has entered an email address on the create-account page.</param>
/// <param name="HasPlatformOwnerRole">Whether the session has been given the platform owner role with the platform owner password.</param>
public sealed record CurrentAccount(Guid Id, string Name, string? Email, bool HasPlatformOwnerRole);

public sealed record AccountDetails(Guid Id, string Name, string? Email);

public static class PlatformOwnerRole
{
    /// <summary>The authorization policy the platform owner's pages require.</summary>
    public const string Policy = "PlatformOwner";

    internal const string Role = "PlatformOwner";
}
