using System.Text.RegularExpressions;

namespace Presentkort.Simulators.PaymentProvider;

internal static partial class BankAccount
{
    public const string ErrorMessage = "Ange clearingnummer och kontonummer, till exempel 8327-9, 123 456 789-0.";

    /// <summary>
    /// The trimmed bank account when it holds a clearing number (four digits, optionally a dash and a fifth) and an
    /// account number of digits with optional spaces and dashes, separated by a comma or spaces; otherwise null. The
    /// account is made up, so no check digit is verified.
    /// </summary>
    public static string? Parse(string? value)
    {
        var account = value?.Trim() ?? "";
        return account.Length <= 40 && Format().IsMatch(account) ? account : null;
    }

    [GeneratedRegex(@"^[0-9]{4}(-?[0-9])?(\s*,\s*|\s+)[0-9]([0-9 -]*[0-9])?$")]
    private static partial Regex Format();
}
