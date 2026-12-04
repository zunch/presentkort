using Presentkort.Listings;

namespace Presentkort.Web.Components;

internal static class ListingStatusText
{
    /// <summary>The status as its badge shows it, such as "Aktiv" or "Såld".</summary>
    public static string Label(ListingStatus status) => status switch
    {
        ListingStatus.Active => "Aktiv",
        ListingStatus.Reserved => "Reserverad",
        ListingStatus.Sold => "Såld",
        _ => "Borttagen",
    };
}
