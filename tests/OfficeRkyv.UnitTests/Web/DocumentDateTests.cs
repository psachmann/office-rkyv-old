using System.Globalization;
using Google.Protobuf.WellKnownTypes;
using OfficeRkyv.UI.Shared;

namespace OfficeRkyv.UnitTests.Web;

public sealed class DocumentDateTests
{
    // Noon UTC, shown in UTC, so the date does not depend on the machine's time zone.
    private static readonly Timestamp Noon = Timestamp.FromDateTimeOffset(
        new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero)
    );

    [Test]
    public async Task English_UsesTheCultureShortDate()
    {
        var text = DocumentDate.Format(Noon, CultureInfo.GetCultureInfo("en-US"), TimeZoneInfo.Utc);

        await Assert.That(text).IsEqualTo("12/2/2026");
    }

    [Test]
    public async Task German_UsesTheGermanShortDate()
    {
        var text = DocumentDate.Format(Noon, CultureInfo.GetCultureInfo("de"), TimeZoneInfo.Utc);

        await Assert.That(text).IsEqualTo("02.12.2026");
    }

    [Test]
    public async Task TheDateIsShownInTheGivenZone()
    {
        // 23:30 UTC on the 2nd is already the 3rd in Berlin (UTC+1 in winter).
        var lateEvening = Timestamp.FromDateTimeOffset(new DateTimeOffset(2026, 12, 2, 23, 30, 0, TimeSpan.Zero));
        var berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

        await Assert
            .That(DocumentDate.Format(lateEvening, CultureInfo.GetCultureInfo("de"), berlin))
            .IsEqualTo("03.12.2026");
    }
}
