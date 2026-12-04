namespace Presentkort.Simulators.PaymentProvider;

/// <summary>
/// The payment provider simulator's public functions, shaped like a real provider's onboarding API. Everything else
/// reaches the platform as messages to its webhook.
/// </summary>
public interface IPaymentProviderSimulator
{
    /// <summary>
    /// Starts an application for a recipient account. The applicant enters a bank account and the tester chooses the
    /// outcome on the simulator page, which then sends the applicant to <paramref name="returnUrl"/>.
    /// </summary>
    Task<RecipientAccountApplicationStarted> StartRecipientAccountApplicationAsync(
        string applicantName, string returnUrl, CancellationToken ct = default);
}

/// <param name="Reference">The provider's reference of the application, carried by its messages.</param>
/// <param name="SimulatorUrl">The simulator page where the applicant continues the application.</param>
public sealed record RecipientAccountApplicationStarted(string Reference, string SimulatorUrl);
