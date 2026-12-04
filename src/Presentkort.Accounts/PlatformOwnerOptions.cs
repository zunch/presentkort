using System.Security.Cryptography;
using System.Text;

namespace Presentkort.Accounts;

internal sealed class PlatformOwnerOptions
{
    public const string Section = "PlatformOwner";
    public const string PasswordKey = Section + ":" + nameof(Password);

    public string Password { get; set; } = "";

    /// <summary>Compares in constant time, independent of how much of the entered password matches.</summary>
    public bool Matches(string? entered) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(entered ?? "")),
            SHA256.HashData(Encoding.UTF8.GetBytes(Password)));
}
