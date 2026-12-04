namespace Presentkort.Simulators.PaymentProvider;

internal sealed class PaymentProviderSimulatorOptions
{
    public const string Section = "PaymentProviderSimulator";
    public const string WebhookUrlKey = Section + ":" + nameof(WebhookUrl);

    /// <summary>The platform's webhook for the payment provider: the app's own address + <c>/payment-provider/webhook</c>.</summary>
    public string WebhookUrl { get; set; } = "";

    public Uri? WebhookUri =>
        Uri.TryCreate(WebhookUrl, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" ? uri : null;
}
