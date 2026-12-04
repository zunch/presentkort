namespace Presentkort.Accounts.Login;

internal static class Paths
{
    public const string Login = "/login";
    public const string CreateAccount = "/create-account";
    public const string More = "/more";
    public const string PlatformOwnerPassword = "/platform-owner/password";
    public const string PlatformOwner = "/platform-owner";
    public const string AccessDenied = "/access-denied";
    public const string RecipientAccount = "/recipient-account";
    public const string PaymentProviderMessages = "/simulator/payment-provider/messages";
    public const string BankIdReturn = "/accounts/bankid/return";
    public const string ReturnUrlParameter = "returnUrl";
    private const string Home = "/";

    /// <summary>
    /// A return address inside the app: a local path starting with a single slash. Anything else, or none,
    /// becomes the start page.
    /// </summary>
    public static string ReturnUrl(string? url)
    {
        var local = !string.IsNullOrEmpty(url)
            && url[0] == '/'
            && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))
            && !url.Any(char.IsControl);
        return local ? url! : Home;
    }

    public static string WithReturnUrl(string page, string returnUrl) =>
        returnUrl == Home ? page : $"{page}?{ReturnUrlParameter}={Uri.EscapeDataString(returnUrl)}";

    public static string LoginAfterFailure(string returnUrl) =>
        $"{Login}?failed=1" + (returnUrl == Home ? "" : $"&{ReturnUrlParameter}={Uri.EscapeDataString(returnUrl)}");
}
