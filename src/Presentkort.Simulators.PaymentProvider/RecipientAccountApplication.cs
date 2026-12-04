namespace Presentkort.Simulators.PaymentProvider;

/// <summary>An application for a recipient account. The bank account stays here, at the payment provider.</summary>
internal sealed class RecipientAccountApplication
{
    public Guid Reference { get; init; }
    public required string ApplicantName { get; init; }
    public required string ReturnUrl { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public string? BankAccount { get; set; }

    /// <summary>The tester's choice; null while the application is open.</summary>
    public RecipientAccountApplicationOutcome? Outcome { get; set; }
}

internal enum RecipientAccountApplicationOutcome
{
    Opened,
    Denied,
    Cancelled,
}
