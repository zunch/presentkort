using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Presentkort.Listings;
using Presentkort.Shared.GiftCardCodes;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Listings;

/// <summary>ADR-005: the code is encrypted with AES-256-GCM tagged by key id, and compared by an HMAC of the merchant and the normalized code.</summary>
public sealed class GiftCardCodeProtectionTests(PostgresContainer postgres)
{
    private const string Code = "QW7R-2K9M-XP4T";

    [Fact]
    public async Task EncryptDecryptAndNormalizedHmac()
    {
        var first = PresentkortApp.NewKey();
        var second = PresentkortApp.NewKey();
        var hmacKey = PresentkortApp.NewKey();

        // Round trip under the active key; a new nonce every time, and no trace of the code in the ciphertext.
        var before = Protector("a", hmacKey, ("a", first));
        var encrypted = before.Encrypt(Code);
        Assert.StartsWith("a:", encrypted);
        Assert.NotEqual(encrypted, before.Encrypt(Code));
        Assert.DoesNotContain(Code, encrypted);
        Assert.DoesNotContain(Code, Encoding.UTF8.GetString(Convert.FromBase64String(encrypted[2..])));
        Assert.Equal(Code, before.Decrypt(encrypted));

        // After the active key changes, a ciphertext under the earlier key id still decrypts, and new ones use the new key.
        var after = Protector("b", hmacKey, ("a", first), ("b", second));
        Assert.Equal(Code, after.Decrypt(encrypted));
        Assert.StartsWith("b:", after.Encrypt(Code));
        Assert.Equal(Code, after.Decrypt(after.Encrypt(Code)));

        // A ciphertext whose key is gone cannot be read.
        Assert.ThrowsAny<Exception>(() => Protector("b", hmacKey, ("b", second)).Decrypt(encrypted));

        // The HMAC: the same code after normalization at one merchant, different at two.
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        await using var scope = app.Services.CreateAsyncScope();
        var listings = (ListingsService)scope.ServiceProvider.GetRequiredService<IListings>();
        var stadens = Guid.CreateVersion7();
        var ahlens = Guid.CreateVersion7();
        Assert.Equal("ABCD1234", ListingsService.NormalizeCode("abcd-1234 "));
        Assert.Equal(
            listings.CodeHmac(stadens, ListingsService.NormalizeCode("abcd-1234 ")),
            listings.CodeHmac(stadens, ListingsService.NormalizeCode("ABCD1234")));
        Assert.NotEqual(
            listings.CodeHmac(stadens, ListingsService.NormalizeCode("ABCD1234")),
            listings.CodeHmac(ahlens, ListingsService.NormalizeCode("ABCD1234")));
        Assert.NotEqual(
            listings.CodeHmac(stadens, ListingsService.NormalizeCode("ABCD1234")),
            listings.CodeHmac(stadens, ListingsService.NormalizeCode("ABCD1235")));
    }

    public static TheoryData<string, string?, string> InvalidKeys => new()
    {
        { "GiftCardCode:ActiveKeyId", null, "GiftCardCode:ActiveKeyId is missing" },
        { "GiftCardCode:ActiveKeyId", "other", "GiftCardCode:EncryptionKeys:other is missing" },
        { $"GiftCardCode:EncryptionKeys:{PresentkortApp.CodeKeyId}", null, $"GiftCardCode:EncryptionKeys:{PresentkortApp.CodeKeyId} is missing" },
        { $"GiftCardCode:EncryptionKeys:{PresentkortApp.CodeKeyId}", Convert.ToBase64String(new byte[16]), $"GiftCardCode:EncryptionKeys:{PresentkortApp.CodeKeyId} must be a 256-bit key" },
        { $"GiftCardCode:EncryptionKeys:{PresentkortApp.CodeKeyId}", "not base64!", $"GiftCardCode:EncryptionKeys:{PresentkortApp.CodeKeyId} must be a 256-bit key" },
        { "GiftCardCode:EncryptionKeys:old", Convert.ToBase64String(new byte[31]), "GiftCardCode:EncryptionKeys:old must be a 256-bit key" },
        { "GiftCardCode:HmacKey", null, "GiftCardCode:HmacKey is missing" },
        { "GiftCardCode:HmacKey", Convert.ToBase64String(new byte[64]), "GiftCardCode:HmacKey must be a 256-bit key" },
    };

    [Theory]
    [MemberData(nameof(InvalidKeys))]
    public void RefusesToStartWithoutValidKeys(string key, string? value, string message)
    {
        // The database does not exist: reaching it would mean the validation had already let the keys through.
        using var app = new PresentkortApp("Host=127.0.0.1;Port=1;Database=missing;Timeout=1", new Dictionary<string, string?>
        {
            [key] = value,
        });

        var error = Assert.ThrowsAny<OptionsValidationException>(() => app.Services);
        Assert.Contains(message, error.Message);
    }

    private static GiftCardCodeProtector Protector(string activeKeyId, string hmacKey, params (string Id, string Key)[] keys) =>
        new(Options.Create(new GiftCardCodeOptions
        {
            ActiveKeyId = activeKeyId,
            EncryptionKeys = keys.ToDictionary(k => k.Id, k => k.Key),
            HmacKey = hmacKey,
        }));
}
