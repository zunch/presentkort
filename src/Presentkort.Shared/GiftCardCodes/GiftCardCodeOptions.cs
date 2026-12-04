using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Presentkort.Shared.GiftCardCodes;

/// <summary>
/// The code's keys from the environment's settings, each the base64 of 32 random bytes:
/// <c>GiftCardCode:ActiveKeyId</c>, <c>GiftCardCode:EncryptionKeys:&lt;id&gt;</c> and <c>GiftCardCode:HmacKey</c>.
/// Earlier encryption keys stay under their ids, so that codes encrypted with them can still be read.
/// </summary>
public sealed class GiftCardCodeOptions
{
    public const string Section = "GiftCardCode";

    public string? ActiveKeyId { get; set; }

    public Dictionary<string, string> EncryptionKeys { get; set; } = [];

    public string? HmacKey { get; set; }
}

public static class GiftCardCodeRegistration
{
    /// <summary>The code protector, whose keys are validated when the app starts, so that the app refuses to start without them.</summary>
    public static IServiceCollection AddGiftCardCodeProtection(this IServiceCollection services)
    {
        services.AddOptions<GiftCardCodeOptions>()
            .BindConfiguration(GiftCardCodeOptions.Section)
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<GiftCardCodeOptions>, GiftCardCodeOptionsValidation>();
        services.AddSingleton<GiftCardCodeProtector>();
        return services;
    }
}

internal sealed class GiftCardCodeOptionsValidation : IValidateOptions<GiftCardCodeOptions>
{
    private const string Prefix = GiftCardCodeOptions.Section + ":";
    private const int KeySize = 32;

    public ValidateOptionsResult Validate(string? name, GiftCardCodeOptions options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.ActiveKeyId))
        {
            failures.Add($"{Prefix}{nameof(options.ActiveKeyId)} is missing from the environment's settings.");
        }
        else if (!options.EncryptionKeys.ContainsKey(options.ActiveKeyId))
        {
            failures.Add($"{Prefix}{nameof(options.EncryptionKeys)}:{options.ActiveKeyId} is missing from the environment's settings.");
        }

        foreach (var (id, key) in options.EncryptionKeys)
        {
            RequireKey($"{Prefix}{nameof(options.EncryptionKeys)}:{id}", key, failures);
        }

        RequireKey(Prefix + nameof(options.HmacKey), options.HmacKey, failures);

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static void RequireKey(string setting, string? value, List<string> failures)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            failures.Add($"{setting} is missing from the environment's settings.");
            return;
        }

        var bytes = new byte[value.Length];
        if (!Convert.TryFromBase64String(value, bytes, out var length) || length != KeySize)
        {
            failures.Add($"{setting} must be a 256-bit key: the base64 of {KeySize} random bytes.");
        }
    }
}
