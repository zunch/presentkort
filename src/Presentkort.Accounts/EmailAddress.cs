namespace Presentkort.Accounts;

internal static class EmailAddress
{
    public const string ErrorMessage = "Ange en giltig e-postadress, till exempel namn@exempel.se.";

    /// <summary>
    /// The trimmed address when its format is valid, otherwise null: no whitespace, exactly one @, a non-empty
    /// part before the @ and a domain containing a dot.
    /// </summary>
    public static string? Parse(string? value)
    {
        var address = value?.Trim() ?? "";
        var parts = address.Split('@');
        var valid = address.Length <= 254
            && !address.Any(char.IsWhiteSpace)
            && parts.Length == 2
            && parts[0].Length > 0
            && parts[1].Contains('.');
        return valid ? address : null;
    }
}
