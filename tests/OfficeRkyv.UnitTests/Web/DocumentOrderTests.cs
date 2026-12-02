using Google.Protobuf.WellKnownTypes;
using OfficeRkyv.Contracts.Documents;
using OfficeRkyv.UI.Shared;

namespace OfficeRkyv.UnitTests.Web;

public sealed class DocumentOrderTests
{
    private static readonly DateTimeOffset Day = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private static DocumentDto Document(string title, DateTimeOffset createdAt) =>
        new()
        {
            Id = Guid.NewGuid().ToString(),
            OwnerId = Guid.NewGuid().ToString(),
            Title = title,
            CreatedAt = Timestamp.FromDateTimeOffset(createdAt),
        };

    // The titles in the order given: a sequence, so the order is part of what is asserted.
    private static string Titles(IEnumerable<DocumentDto> documents) =>
        string.Join(", ", documents.Select(document => document.Title));

    [Test]
    public async Task TheNewestDocumentComesFirst()
    {
        var older = Document("lease", Day);
        var newer = Document("invoice", Day.AddMinutes(5));

        await Assert.That(Titles(DocumentOrder.NewestFirst([older, newer]))).IsEqualTo("invoice, lease");
    }

    [Test]
    public async Task DocumentsAddedAtTheSameInstant_AreOrderedByTitle_IgnoringCase()
    {
        var lower = Document("invoice", Day);
        var upper = Document("Lease", Day);
        var middle = Document("Mortgage", Day);

        await Assert
            .That(Titles(DocumentOrder.NewestFirst([middle, upper, lower])))
            .IsEqualTo("invoice, Lease, Mortgage");
    }

    [Test]
    public async Task AnEmptyList_StaysEmpty()
    {
        await Assert.That(DocumentOrder.NewestFirst([])).IsEmpty();
    }

    [Test]
    public async Task TheInputIsNotChanged()
    {
        var older = Document("lease", Day);
        var newer = Document("invoice", Day.AddMinutes(5));
        var input = new List<DocumentDto> { older, newer };

        DocumentOrder.NewestFirst(input);

        await Assert.That(input[0]).IsSameReferenceAs(older);
    }
}
