using OfficeRkyv.Contracts.Documents;

namespace OfficeRkyv.UI.Shared;

/// <summary>
/// The order of a document list: newest first, by when each document was added, and by title among documents added
/// at the same instant. Renaming or filing a document does not move it. The API does not order its lists, so the UI
/// does; search results keep the server's order and do not use this.
/// </summary>
public static class DocumentOrder
{
    public static IReadOnlyList<DocumentDto> NewestFirst(IEnumerable<DocumentDto> documents) =>
        documents
            .OrderByDescending(document => document.CreatedAt.ToDateTimeOffset())
            .ThenBy(document => document.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
}
