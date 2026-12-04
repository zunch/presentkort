using System.Text.RegularExpressions;

namespace Presentkort.Simulators.BankId;

internal sealed partial record TestIdentity(string PersonalIdentityNumber, string Name)
{
    /// <summary>
    /// A personal identity number in the form YYYYMMDD-NNNN and a name. The identities are made up, so no check digit is
    /// verified.
    /// </summary>
    public static (TestIdentity? Identity, string? PersonalIdentityNumberError, string? NameError) Parse(
        string? personalIdentityNumber, string? name)
    {
        var number = personalIdentityNumber?.Trim() ?? "";
        var trimmedName = name?.Trim() ?? "";
        var numberError = PersonalIdentityNumberFormat().IsMatch(number) ? null : "Ange personnummer som ÅÅÅÅMMDD-NNNN.";
        var nameError = trimmedName.Length is > 0 and <= 200 ? null : "Ange ett namn.";
        return numberError is null && nameError is null
            ? (new TestIdentity(number, trimmedName), null, null)
            : (null, numberError, nameError);
    }

    public string Initials =>
        string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => char.ToUpperInvariant(part[0])));

    [GeneratedRegex("^[0-9]{8}-[0-9]{4}$")]
    private static partial Regex PersonalIdentityNumberFormat();
}
