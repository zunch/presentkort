using Presentkort.Shared.Formatting;

namespace Presentkort.Web.Components;

internal static class MerchantAvatar
{
    /// <summary>The merchant's initials for its avatar: the first letters of two words, or the first two letters of one, such as "SB" or "ÅH".</summary>
    public static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var initials = words.Length >= 2
            ? string.Concat(words[0][0], words[1][0])
            : new string(name.Trim().Take(2).ToArray());
        return initials.ToUpper(SwedishFormat.Culture);
    }
}
