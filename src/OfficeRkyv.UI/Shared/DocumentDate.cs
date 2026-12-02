using System.Globalization;
using Google.Protobuf.WellKnownTypes;

namespace OfficeRkyv.UI.Shared;

/// <summary>
/// The date a document was added, as a person reads it on a tile: a short date in the culture's format, in local time
/// (the host's time zone, where the user is).
/// </summary>
public static class DocumentDate
{
    /// <param name="createdAt">When the document was added.</param>
    /// <param name="culture">The culture whose short date format is used.</param>
    /// <param name="zone">The time zone to show the date in; the host's local zone when none is given.</param>
    public static string Format(Timestamp createdAt, CultureInfo culture, TimeZoneInfo? zone = null)
    {
        var local = TimeZoneInfo.ConvertTime(createdAt.ToDateTimeOffset(), zone ?? TimeZoneInfo.Local);
        return local.ToString("d", culture);
    }
}
