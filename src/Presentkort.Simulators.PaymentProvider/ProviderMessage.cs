namespace Presentkort.Simulators.PaymentProvider;

/// <summary>
/// A message from the payment provider to the platform, queued until the webhook acknowledges it. Sending it again
/// queues the same message, with the same id, once more.
/// </summary>
internal sealed class ProviderMessage
{
    public Guid Id { get; init; }
    public ProviderMessageType Type { get; init; }
    public required string Reference { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public ProviderMessageStatus Status { get; set; } = ProviderMessageStatus.Queued;

    /// <summary>How many times the webhook has acknowledged the message.</summary>
    public int DeliveryCount { get; set; }

    public DateTimeOffset? LastDeliveredAt { get; set; }
}

internal enum ProviderMessageStatus
{
    Queued,
    Delivered,
}

internal enum ProviderMessageType
{
    RecipientAccountOpened,
    RecipientAccountDenied,
    RecipientAccountCancelled,
}

/// <summary>The message list's filters; later stories add the payment, payout and refund types.</summary>
internal enum ProviderMessageCategory
{
    Payment,
    RecipientAccount,
    Payout,
    Refund,
}

internal static class ProviderMessageTypes
{
    public static ProviderMessageCategory Category(this ProviderMessageType type) => type switch
    {
        ProviderMessageType.RecipientAccountOpened
            or ProviderMessageType.RecipientAccountDenied
            or ProviderMessageType.RecipientAccountCancelled => ProviderMessageCategory.RecipientAccount,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    /// <summary>The type in the provider's message format.</summary>
    public static string WireName(this ProviderMessageType type) => type switch
    {
        ProviderMessageType.RecipientAccountOpened => "recipient_account.opened",
        ProviderMessageType.RecipientAccountDenied => "recipient_account.denied",
        ProviderMessageType.RecipientAccountCancelled => "recipient_account.cancelled",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    public static string DisplayName(this ProviderMessageType type) => type switch
    {
        ProviderMessageType.RecipientAccountOpened => "Mottagarkonto öppnat",
        ProviderMessageType.RecipientAccountDenied => "Mottagarkonto nekat",
        ProviderMessageType.RecipientAccountCancelled => "Ansökan om mottagarkonto avbruten",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };
}
