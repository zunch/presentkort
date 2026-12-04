namespace Presentkort.Accounts;

/// <summary>
/// One application for a recipient account at the payment provider. The account's newest application is its
/// recipient account; a cancelled one leaves none.
/// </summary>
internal sealed class RecipientAccountApplication
{
    /// <summary>Orders an account's applications: the highest is the newest.</summary>
    public long Id { get; init; }
    public Guid AccountId { get; init; }
    public required string ProviderReference { get; init; }
    public RecipientAccountApplicationStatus Status { get; set; } = RecipientAccountApplicationStatus.Applied;
    public DateTimeOffset AppliedAt { get; init; }
    public DateTimeOffset? DecidedAt { get; set; }
}

internal enum RecipientAccountApplicationStatus
{
    Applied,
    Opened,
    Denied,
    Cancelled,
}
