using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Presentkort.Shared.GiftCardCodes;

/// <summary>
/// Protects the gift card code, a document of value (ADR-005): encrypts it with AES-256-GCM under the active key and
/// tags each ciphertext with its key id, so that a ciphertext under an earlier key still decrypts after the active key
/// changes, and gives a keyed HMAC under a separate key for comparing codes without decrypting them.
/// </summary>
public sealed class GiftCardCodeProtector
{
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const char Separator = ':';

    private readonly string _activeKeyId;
    private readonly IReadOnlyDictionary<string, byte[]> _keys;
    private readonly byte[] _hmacKey;

    public GiftCardCodeProtector(IOptions<GiftCardCodeOptions> options)
    {
        var value = options.Value;
        _activeKeyId = value.ActiveKeyId!;
        _keys = value.EncryptionKeys.ToDictionary(k => k.Key, k => Convert.FromBase64String(k.Value), StringComparer.Ordinal);
        _hmacKey = Convert.FromBase64String(value.HmacKey!);
    }

    /// <summary>The code as <c>keyId:base64(nonce, ciphertext, tag)</c>, under the active key.</summary>
    public string Encrypt(string code)
    {
        var plaintext = Encoding.UTF8.GetBytes(code);
        var sealedCode = new byte[NonceSize + plaintext.Length + TagSize];
        var nonce = sealedCode.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_keys[_activeKeyId], TagSize);
        aes.Encrypt(nonce, plaintext, sealedCode.AsSpan(NonceSize, plaintext.Length), sealedCode.AsSpan(NonceSize + plaintext.Length),
            Encoding.UTF8.GetBytes(_activeKeyId));
        return _activeKeyId + Separator + Convert.ToBase64String(sealedCode);
    }

    /// <summary>The code from a ciphertext that <see cref="Encrypt"/> gave, under the key its key id names.</summary>
    public string Decrypt(string protectedCode)
    {
        var separator = protectedCode.IndexOf(Separator);
        var keyId = protectedCode[..separator];
        if (!_keys.TryGetValue(keyId, out var key))
        {
            throw new CryptographicException($"The key id {keyId} of a protected code is not among the configured keys.");
        }

        var sealedCode = Convert.FromBase64String(protectedCode[(separator + 1)..]);
        var length = sealedCode.Length - NonceSize - TagSize;
        var plaintext = new byte[length];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(sealedCode.AsSpan(0, NonceSize), sealedCode.AsSpan(NonceSize, length), sealedCode.AsSpan(NonceSize + length),
            plaintext, Encoding.UTF8.GetBytes(keyId));
        return Encoding.UTF8.GetString(plaintext);
    }

    /// <summary>HMAC-SHA256 of the value under the HMAC key, which is separate from the encryption keys.</summary>
    public byte[] Hmac(string value) => HMACSHA256.HashData(_hmacKey, Encoding.UTF8.GetBytes(value));
}
