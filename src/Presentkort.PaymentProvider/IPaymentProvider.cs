namespace Presentkort.PaymentProvider;

/// <summary>The payment provider as the platform sees it.</summary>
public interface IPaymentProvider
{
    /// <summary>
    /// Starts an application for a recipient account at the payment provider, records it as the account's newest
    /// application, and gives the provider's page where the applicant continues. The provider sends the applicant to
    /// <paramref name="returnUrl"/> when the application is finished; its outcome arrives later as a message.
    /// </summary>
    Task<string> StartRecipientAccountApplicationAsync(Guid accountId, string applicantName, string returnUrl, CancellationToken ct = default);

    /// <summary>The provider's page for an application this layer started, or null when it did not start one with the reference.</summary>
    Task<string?> GetRecipientAccountApplicationUrlAsync(string providerReference, CancellationToken ct = default);
}
